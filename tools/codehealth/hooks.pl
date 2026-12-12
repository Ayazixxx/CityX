#!/usr/bin/perl
# Listeners put on and never taken off, and things made and never destroyed.
#
#   perl tools/codehealth/hooks.pl
#
# 1. In the game's own code: a method hooked to an event ("X.Changed += OnChanged") with no "-= OnChanged" anywhere
#    in the same class (its partial files count as one). A listener left on a static event, or on something that
#    outlives the listener, keeps a dead object alive and is called on it.
# 2. Classes that make a Material, Mesh, Texture2D or RenderTexture at run time and never call Destroy or Release:
#    Unity does not collect these with the object that made them.
# Both lists are for a person to read: two things that live and die together need no unhooking, and a thing meant
# to live as long as the game is not a fault.
use strict;
use warnings;
use FindBin;
use lib $FindBin::Bin;
use CodeText;

my (%text, %where, %events);
for my $f (CodeText::files()) {
    next if CodeText::is_test($f) || CodeText::is_editor($f);
    my $stripped = CodeText::stripped(CodeText::read_file($f), 0);
    (my $class = $f) =~ s{.*/}{};
    $class =~ s/\..*//;
    $text{$class} .= "\n" . $stripped;
    $events{$1} = 1 while $stripped =~ /\bevent\s+[\w<>,\.\?\s]+?\s+(\w+)\s*[;={]/g;
    my $number = 0;
    for my $line (split /\n/, $stripped) {
        $number++;
        push @{ $where{$class} }, [CodeText::short($f), $number, $line]
            if $line =~ /\+=\s*[A-Za-z_][\w\.]*\s*;/ || $line =~ /\bnew (Material|Mesh|Texture2D|RenderTexture)\s*\(/;
    }
}

print "Listeners put on and not taken off in the same class:\n";
for my $class (sort keys %where) {
    for my $hit (@{ $where{$class} }) {
        my ($f, $number, $line) = @$hit;
        next unless $line =~ /(\w+)\s*\+=\s*([A-Za-z_][\w\.]*)\s*;/;
        my ($event, $handler) = ($1, $2);
        next unless $events{$event};          # something declared an event, not a sum
        next if $text{$class} =~ /-=\s*\Q$handler\E\s*;/;
        print "  $f:$number  $event += $handler\n";
    }
}

print "\nClasses that make a Material, Mesh, Texture2D or RenderTexture and never destroy or release anything:\n";
for my $class (sort keys %where) {
    my %kinds;
    for my $hit (@{ $where{$class} }) {
        $kinds{$_}++ for $hit->[2] =~ /\bnew (Material|Mesh|Texture2D|RenderTexture)\s*\(/g;
    }
    next unless %kinds;
    next if $text{$class} =~ /\b(?:Destroy|DestroyImmediate|Release|ReleaseTemporary)\s*\(/;
    my ($first) = grep { $_->[2] =~ /\bnew (?:Material|Mesh|Texture2D|RenderTexture)\s*\(/ } @{ $where{$class} };
    printf "  %-28s %-34s %s:%d\n", $class, join(', ', map { "$_ x$kinds{$_}" } sort keys %kinds), $first->[0], $first->[1];
}
