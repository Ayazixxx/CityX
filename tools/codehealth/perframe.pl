#!/usr/bin/perl
# What the code run every frame makes or searches for (docs/CODE_STYLE.md rule 8).
#
#   perl tools/codehealth/perframe.pl
#
# For every class of the game's own code: its Update, LateUpdate, FixedUpdate (and Tick, which the player's body is
# driven by) and every method of the same class they call, however deep. In those, each line that makes a
# collection, an array or a string, uses LINQ, asks Unity for a list, or searches the scene is listed with the way
# to it. Much of what is listed runs only now and then (inside an "if" that is rarely true): it is a list to read,
# and the profiler's "Top by GARBAGE" table (ProfileReport) says which of it matters.
use strict;
use warnings;
use FindBin;
use lib $FindBin::Bin;
use CodeText;

my @seeds = qw(Update LateUpdate FixedUpdate Tick OnAnimatorIK OnAnimatorMove OnRenderObject OnWillRenderObject);

my @checks = (
    ['a new collection',      qr/\bnew\s+(?:List|Dictionary|HashSet|Queue|Stack|SortedList|LinkedList|StringBuilder)\s*</],
    ['a new array',           qr/\bnew\s+[\w\.<>]+\s*\[[^\]]/],
    ['a new array',           qr/\bnew\s*\[\s*\]\s*\{/],
    ['LINQ',                  qr/\.(?:Where|Select|SelectMany|Any|All|First|FirstOrDefault|Last|LastOrDefault|OrderBy|OrderByDescending|ToList|ToArray|ToDictionary|Distinct|Concat|Skip|Sum|Aggregate|Cast|OfType|GroupBy|Reverse)\s*\(/],
    ['a list from Unity',     qr/\b(?:GetComponentsInChildren|GetComponents|GetComponentsInParent)\s*<[^>]+>\s*\(\s*(?:true|false)?\s*\)/],
    ['a list from Unity',     qr/\bPhysics\.(?:RaycastAll|SphereCastAll|CapsuleCastAll|BoxCastAll|OverlapSphere|OverlapBox|OverlapCapsule)\s*\(/],
    ['a list from Unity',     qr/\.(?:vertices|triangles|normals|uv|colors32|colors|bones|sharedMaterials|materials|bindposes|boneWeights)\b(?!\s*=)/],
    ['a scene search',        qr/\b(?:FindObjectsByType|FindObjectOfType|FindObjectsOfType|FindFirstObjectByType|FindAnyObjectByType)\s*</],
    ['a scene search',        qr/\bGameObject\.(?:Find|FindWithTag|FindGameObjectsWithTag)\s*\(/],
    ['a string',              qr/\$"/],
    ['a string',              qr/\bstring\.(?:Format|Join|Concat)\s*\(/],
    ['a string',              qr/\.(?:name|tag)\s*(?:==|!=|\.)/],
    ['three to Max or Min',   qr/\bMathf\.(?:Max|Min)\s*\(\s*[^(),]+,\s*[^(),]+,\s*[^()]+\)/],
    ['a material of its own', qr/\.material\b(?!s)/],
    ['a wait object',         qr/\bnew\s+WaitFor\w+\s*\(/],
);

# class => { method => [file, line, body] }, the partial files of a class together
my %classes;
for my $f (CodeText::files()) {
    next if CodeText::is_test($f) || CodeText::is_editor($f);
    my $stripped = CodeText::stripped(CodeText::read_file($f), 0);
    (my $class = $f) =~ s{.*/}{};
    $class =~ s/\..*//;
    for my $m (CodeText::methods($stripped)) {
        my ($name, $line, $body) = @$m;
        push @{ $classes{$class}{$name} }, [CodeText::short($f), $line, $body];
    }
}

my $found = 0;
for my $class (sort keys %classes) {
    my $methods = $classes{$class};
    my %way;      # method => how it is reached
    my @todo = grep { $methods->{$_} } @seeds;
    $way{$_} = $_ for @todo;
    while (@todo) {
        my $name = shift @todo;
        for my $version (@{ $methods->{$name} }) {
            while ($version->[2] =~ /\b([A-Z]\w*)\s*(?:<[^<>()]*>)?\s*\(/g) {
                my $called = $1;
                next if $way{$called} || !$methods->{$called};
                $way{$called} = "$way{$name} > $called";
                push @todo, $called;
            }
        }
    }
    my @lines;
    for my $name (sort { $way{$a} cmp $way{$b} } keys %way) {
        for my $version (@{ $methods->{$name} }) {
            my ($file, $line, $body) = @$version;
            my $number = $line - 1;
            for my $text (split /\n/, $body) {
                $number++;
                for my $check (@checks) {
                    next unless $text =~ $check->[1];
                    (my $shown = $text) =~ s/^\s+//;
                    push @lines, sprintf("    %-22s %s:%d  [%s]\n        %s\n", $check->[0], $file, $number, $way{$name}, substr($shown, 0, 150));
                    last;
                }
            }
        }
    }
    next unless @lines;
    $found += @lines;
    print "$class\n", @lines;
}
print "\n$found lines.\n";
