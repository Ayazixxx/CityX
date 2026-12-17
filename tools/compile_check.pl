#!/usr/bin/perl
# Compiles CityX's C# WITHOUT opening Unity (15-50 s for everything): Unity's own compiler with the arguments Unity last used, so errors and
# warnings are the ones it would give. Writes only to CityX/Library/CompileCheck. In Git Bash:
#   perl tools/compile_check.pl [--out NAME] [--overlay DIR] [--define SYMBOL] [Assembly ...]
# Assembly: e.g. Weapons or Weapons.Editor; none named = all but the editor ones, in dependency order (the first run of a --out NAME must be all).
# --overlay DIR: the files under DIR (CityX/Assets/CityX/..., a C:/ path) stand in for the project's own, or are added; DIR/DELETED.txt names
#   files left out, one a line. --define: CITYX_BENCH for the benchmarks' code, which is otherwise not looked at.
# Not checked: FishNet's code weaving. Unity must have compiled the project once on this machine (its .rsp files).
use strict;
use warnings;
use Cwd qw(abs_path);
use File::Basename qw(dirname);
use File::Find;
use File::Path qw(make_path);

my $root = abs_path(dirname(__FILE__) . "/..") . "/CityX";
$root =~ s{^/([a-z])/}{\U$1:/};
my ($version) = slurp("$root/ProjectSettings/ProjectVersion.txt") =~ /m_EditorVersion:\s*(\S+)/;
my $unity = "C:/Program Files/Unity/Hub/Editor/$version/Editor/Data";

my ($name, $overlay) = ("main", undef);
my (@defines, @want);
while (@ARGV) {
    my $a = shift;
    if    ($a eq '--out')     { $name = shift }
    elsif ($a eq '--overlay') { $overlay = shift }
    elsif ($a eq '--define')  { push @defines, shift }
    else                      { push @want, $a }
}

my @order = (
    ['CityX.Core', 'Core'], ['CityX.Items', 'Items'], ['CityX.World', 'World'], ['CityX.Net', 'Net'], ['CityX.Character', 'Character'], ['CityX.Vehicles', 'Vehicles'],
    ['CityX.Weapons', 'Weapons'], ['CityX.Wearables', 'Wearables'], ['CityX.View', 'View'], ['CityX.UI', 'UI'],
    ['CityX.Character.Editor', 'Character/Editor'], ['CityX.Weapons.Editor', 'Weapons/Editor'], ['CityX.Wearables.Editor', 'Wearables/Editor'],
    ['CityX.Vehicles.Editor', 'Vehicles/Editor'], ['CityX.UI.Editor', 'UI/Editor'], ['CityX.View.Editor', 'View/Editor'],
    ['CityX.Tests.EditMode', 'Tests/EditMode'], ['CityX.Tests.PlayMode', 'Tests/PlayMode'],
);

# The editor's own build folder: the one that knows the tests.
opendir(my $artifacts, "$root/Library/Bee/artifacts") or die "Unity has not compiled the project on this machine yet\n";
my ($dag) = sort { -M "$root/Library/Bee/artifacts/$a" <=> -M "$root/Library/Bee/artifacts/$b" }
    grep { /\.dag$/ && -e "$root/Library/Bee/artifacts/$_/CityX.Tests.EditMode.rsp" } readdir $artifacts;
die "no editor build folder in Library/Bee/artifacts\n" unless $dag;
my $dagPath = "Library/Bee/artifacts/$dag";
my $dagMatch = quotemeta $dagPath;

my $out = "$root/Library/CompileCheck/$name";
make_path($out);
my $errors = 0;
for my $entry (@order) {
    my ($assembly, $folder) = @$entry;
    next if @want && !grep { $_ eq $assembly || "CityX.$_" eq $assembly } @want;
    next if !@want && $assembly =~ /Editor$/;

    my @arguments;
    for (split /\r?\n/, slurp("$root/$dagPath/$assembly.rsp")) {
        next if /\.cs"?$/ || /^[-\/](analyzer|additionalfile|refout|out|generatedfilesout|ruleset|analyzerconfig)/i;
        s{$dagMatch/(CityX\.[A-Za-z.]+)\.ref\.dll}{$out/$1.dll} if m{$dagMatch/(CityX\.[A-Za-z.]+)\.ref\.dll} && -e "$out/$1.dll";
        push @arguments, $_;
    }
    my %source = sources("$root/Assets/CityX/$folder", "$root/Assets/CityX/$folder");
    if ($overlay) {
        %source = (%source, sources("$overlay/CityX/Assets/CityX/$folder", "$root/Assets/CityX/$folder"));
        if (open my $deleted, '<', "$overlay/DELETED.txt") {
            while (my $path = <$deleted>) {
                $path =~ s/^\s+|\s+$//g;
                delete $source{$1} if $path =~ m{^CityX/Assets/CityX/\Q$folder\E/(.+)$};
            }
        }
    }

    my $response = "$out/$assembly.rsp";
    open my $file, '>', $response or die "$response: $!\n";
    print $file map { "$_\n" } @arguments, "-out:\"$out/$assembly.dll\"", (map { "-define:$_" } @defines), (map { "\"$source{$_}\"" } sort keys %source);
    close $file;

    chdir $root;
    my @said = grep { /\b(error|warning)\b/ } split /\r?\n/, `"$unity/NetCoreRuntime/dotnet.exe" "$unity/DotNetSdkRoslyn/csc.dll" -noconfig -nologo "\@$response" 2>&1`;
    my $failed = grep { /\berror\b/ } @said;
    $errors += $failed;
    printf "%-24s %4d files  %d errors  %d warnings\n", $assembly, scalar(keys %source), $failed, @said - $failed;
    print "  $_\n" for @said[0 .. ($#said > 24 ? 24 : $#said)];
    last if $failed;
}
print $errors ? "NOT OK\n" : "OK\n";
exit($errors ? 1 : 0);

# An assembly's sources under a folder, by their path in it: not those of an assembly nested in it (its Editor), nor folders ending in ~.
sub sources {
    my ($base, $project) = @_;
    my %found;
    return %found unless -d $base;
    find({ no_chdir => 1, wanted => sub {
        my $path = length($_) > length($base) ? substr($_, length($base) + 1) : '';
        if (-d $_ && $path ne '' && (/~$/ || glob("\"$project/$path/*.asmdef\""))) { $File::Find::prune = 1; return; }
        $found{$path} = $_ if /\.cs$/;
    } }, $base);
    return %found;
}

sub slurp {
    my ($path) = @_;
    open my $file, '<', $path or die "$path: $!\n";
    local $/;
    return <$file>;
}
