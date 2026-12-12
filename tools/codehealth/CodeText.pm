package CodeText;
# What the code-health scripts share: the list of the game's source files, and a file's text with its comments
# (and, if asked, its strings) blanked out, every line still on its own line number.
use strict;
use warnings;
use File::Find;
use File::Basename;
use Cwd 'abs_path';

our $Root = abs_path(dirname(abs_path(__FILE__)) . '/../../CityX/Assets/CityX');

# Every .cs file of the project, the old grid city (the ~ folders) and the networking sandbox left out.
sub files {
    my @files;
    find(sub {
        my $p = $File::Find::name;
        push @files, $p if $p =~ /\.cs$/ && $p !~ m{~/} && $p !~ m{/Spike/};
    }, $Root);
    return sort @files;
}

sub is_test { return $_[0] =~ m{/Tests/}; }
sub is_editor { return $_[0] =~ m{/Editor/}; }
sub short { my $p = shift; $p =~ s{^\Q$Root\E/}{}; return $p; }

sub read_file {
    my $path = shift;
    open my $h, '<:raw', $path or die "cannot read $path: $!";
    local $/;
    my $text = <$h>;
    close $h;
    $text =~ s/\r\n/\n/g;
    return $text;
}

# The text without its comments; with $strings false, what stands inside a string is blanked too (the quotes stay,
# and an interpolated string keeps its $). Newlines are kept, so line numbers hold.
sub stripped {
    my ($text, $strings) = @_;
    my $out = '';
    my $length = length $text;
    my $i = 0;
    while ($i < $length) {
        my $two = substr($text, $i, 2);
        my $c = substr($text, $i, 1);
        if ($two eq '//') {
            my $end = index($text, "\n", $i);
            $end = $length if $end < 0;
            $i = $end;
        } elsif ($two eq '/*') {
            my $end = index($text, '*/', $i + 2);
            $end = $end < 0 ? $length : $end + 2;
            (my $kept = substr($text, $i, $end - $i)) =~ s/[^\n]//g;
            $out .= $kept;
            $i = $end;
        } elsif ($c eq '"' || ($c eq '@' && substr($text, $i + 1, 1) eq '"') || ($two eq '$@' && substr($text, $i + 2, 1) eq '"') || ($two eq '@$' && substr($text, $i + 2, 1) eq '"')) {
            my $verbatim = $c ne '"';
            my $start = $i;
            $i = index($text, '"', $i) + 1;
            while ($i < $length) {
                my $d = substr($text, $i, 1);
                if ($verbatim) {
                    if ($d eq '"') { if (substr($text, $i + 1, 1) eq '"') { $i += 2; next; } $i++; last; }
                } else {
                    if ($d eq '\\') { $i += 2; next; }
                    if ($d eq '"' || $d eq "\n") { $i++; last; }
                }
                $i++;
            }
            my $literal = substr($text, $start, $i - $start);
            if ($strings) { $out .= $literal; }
            else { (my $kept = $literal) =~ s/[^\n"]//g; $out .= $kept; }
        } elsif ($c eq "'") {
            my $end = $i + 1;
            while ($end < $length) {
                my $d = substr($text, $end, 1);
                if ($d eq '\\') { $end += 2; next; }
                $end++;
                last if $d eq "'" || $d eq "\n";
            }
            $out .= $strings ? substr($text, $i, $end - $i) : "' '";
            $i = $end;
        } else {
            $out .= $c;
            $i++;
        }
    }
    return $out;
}

# The methods of a stripped text: [name, line of its head, body] for each, by matching braces after a head that
# looks like one. Expression-bodied methods are given their one expression.
my $Head = qr/(?:(?:public|private|protected|internal|static|virtual|override|sealed|async|new|unsafe|abstract|extern|partial)\s+)+[\w<>\[\],\.\?\s\(\)]*?\b(\w+)\s*(?:<[^<>()]*>)?\s*\(/;
sub methods {
    my $text = shift;
    my @methods;
    while ($text =~ /$Head/g) {
        my $name = $1;
        my $at = pos($text);
        next if $name =~ /^(if|while|for|foreach|switch|using|lock|return|new|typeof|nameof|sizeof|default|catch|fixed|when|base|this)$/;
        # to the end of the parameter list
        my $depth = 1;
        my $i = $at;
        while ($i < length $text && $depth > 0) {
            my $c = substr($text, $i, 1);
            $depth++ if $c eq '(';
            $depth-- if $c eq ')';
            $i++;
        }
        my $rest = substr($text, $i, 400);
        my $body;
        if ($rest =~ /^(\s*(?:where\s[^{;=]*)?)\{/) {
            my $open = $i + length($1);
            my $d = 0;
            my $j = $open;
            while ($j < length $text) {
                my $c = substr($text, $j, 1);
                $d++ if $c eq '{';
                if ($c eq '}') { $d--; last if $d == 0; }
                $j++;
            }
            $body = substr($text, $open, $j - $open + 1);
            pos($text) = $open + 1;
        } elsif ($rest =~ /^(\s*(?:where\s[^{;=]*)?)=>/) {
            my $open = $i + length($1);
            my $end = index($text, ';', $open);
            $end = length $text if $end < 0;
            $body = substr($text, $open, $end - $open + 1);
            pos($text) = $end;
        } else {
            next;
        }
        my $line = 1 + (substr($text, 0, $at) =~ tr/\n//);
        push @methods, [$name, $line, $body];
    }
    return @methods;
}

1;
