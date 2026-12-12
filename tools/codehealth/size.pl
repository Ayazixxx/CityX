#!/usr/bin/perl
# The biggest files and the longest methods of the game's own code (docs/CODE_STYLE.md rule 2).
#
#   perl tools/codehealth/size.pl [--files N] [--methods N] [--editor]
#
# Files past N lines (1000 unless said) and methods past N lines (150 unless said), longest first. A table of data
# (the strikes' keyframes) is long without being tangled: the list is for a person to read.
use strict;
use warnings;
use FindBin;
use lib $FindBin::Bin;
use CodeText;

my ($fileLimit, $methodLimit, $editor) = (1000, 150, 0);
while (@ARGV) {
    my $a = shift @ARGV;
    if ($a eq '--files') { $fileLimit = shift @ARGV; }
    elsif ($a eq '--methods') { $methodLimit = shift @ARGV; }
    elsif ($a eq '--editor') { $editor = 1; }
}

my (@files, @methods);
for my $f (CodeText::files()) {
    next if CodeText::is_test($f) || (!$editor && CodeText::is_editor($f));
    my $text = CodeText::read_file($f);
    my $lines = ($text =~ tr/\n//);
    push @files, [$lines, CodeText::short($f)] if $lines > $fileLimit;
    for my $m (CodeText::methods(CodeText::stripped($text, 0))) {
        my ($name, $line, $body) = @$m;
        my $long = 1 + ($body =~ tr/\n//);
        push @methods, [$long, CodeText::short($f) . ":$line", $name] if $long > $methodLimit;
    }
}

print scalar(@files), " files past $fileLimit lines:\n";
printf "  %5d  %s\n", @$_ for sort { $b->[0] <=> $a->[0] } @files;
print "\n", scalar(@methods), " methods past $methodLimit lines:\n";
printf "  %5d  %-28s %s\n", $_->[0], $_->[2], $_->[1] for sort { $b->[0] <=> $a->[0] } @methods;
