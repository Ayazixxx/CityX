#!/usr/bin/perl
# Blocks of code repeated in more than one place (docs/CODE_STYLE.md rule 1).
#
#   perl tools/codehealth/repeated.pl [--lines N] [--tests] [--editor] [folder ...]
#
# A line counts once it is trimmed; blank lines, comments, lone braces, attributes and "using" lines do not count.
# A block is N such lines in a row (8 unless said) that stand in the same order somewhere else. Runs of blocks are
# joined and listed longest first, each with one other place it stands. The game's own code is read unless
# --tests or --editor asks for those too.
use strict;
use warnings;
use File::Find;
use File::Basename;
use Cwd 'abs_path';

my $n = 8;
my ($tests, $editor) = (0, 0);
my @roots;
while (@ARGV) {
    my $a = shift @ARGV;
    if ($a eq '--lines') { $n = shift @ARGV; }
    elsif ($a eq '--tests') { $tests = 1; }
    elsif ($a eq '--editor') { $editor = 1; }
    else { push @roots, $a; }
}
my $code = abs_path(dirname(abs_path($0)) . '/../../CityX/Assets/CityX');
@roots = ($code) unless @roots;

my @files;
find(sub {
    my $p = $File::Find::name;
    return unless $p =~ /\.cs$/;
    return if $p =~ m{~/} || $p =~ m{/Spike/};
    return if !$tests && $p =~ m{/Tests/};
    return if !$editor && $p =~ m{/Editor/};
    push @files, $p;
}, @roots);

my (%at, %kept);
my $counted = 0;
for my $f (sort @files) {
    open my $h, '<', $f or next;
    my @kept;
    my $number = 0;
    while (my $l = <$h>) {
        $number++;
        $l =~ s/\r?\n$//;
        $l =~ s/^\s+|\s+$//g;
        next if $l eq '' || $l =~ m{^//} || $l =~ /^using\s/ || $l =~ /^[{}()\];,]+$/ || $l =~ /^\[.*\]$/;
        next if $l =~ /^(else|break;|continue;|return;|return (true|false|null);|yield return null;|yield break;)$/;
        push @kept, [$l, $number];
    }
    close $h;
    $kept{$f} = \@kept;
    $counted += @kept;
    for my $i (0 .. $#kept - $n + 1) {
        push @{ $at{ join("\n", map { $kept[$_][0] } $i .. $i + $n - 1) } }, [$f, $i];
    }
}

# Every counted line that is part of a block standing somewhere else too.
my (%repeated, %other);
for my $key (keys %at) {
    my @places = @{ $at{$key} };
    next unless @places > 1;
    for my $p (@places) {
        my ($f, $i) = @$p;
        my ($elsewhere) = grep { $_->[0] ne $f || abs($_->[1] - $i) >= $n } @places;
        next unless $elsewhere;
        for my $k ($i .. $i + $n - 1) {
            $repeated{$f}{$k} = 1;
            $other{$f}{$k} //= [$elsewhere->[0], $elsewhere->[1] + ($k - $i)];
        }
    }
}

my @runs;
my $total = 0;
for my $f (sort keys %repeated) {
    my @ks = sort { $a <=> $b } keys %{ $repeated{$f} };
    $total += @ks;
    my $start = $ks[0];
    my $last = $start;
    for my $k (@ks[1 .. $#ks], -1) {
        if ($k == $last + 1) { $last = $k; next; }
        push @runs, [$last - $start + 1, $f, $start, $last];
        ($start, $last) = ($k, $k);
    }
}

sub short { my $p = shift; $p =~ s{^\Q$code\E/}{}; return $p; }

printf "%d of %d counted lines stand in a block of %d or more that is repeated (%.1f%%), in %d runs.\n\n",
    $total, $counted, $n, $counted ? 100.0 * $total / $counted : 0, scalar @runs;
for my $r (sort { $b->[0] <=> $a->[0] || $a->[1] cmp $b->[1] } @runs) {
    my ($length, $f, $start, $last) = @$r;
    my $o = $other{$f}{$start};
    printf "%4d lines  %s:%d-%d\n            also %s:%d\n", $length, short($f), $kept{$f}[$start][1], $kept{$f}[$last][1],
        short($o->[0]), $kept{ $o->[0] }[ $o->[1] ][1];
}
