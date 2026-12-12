#!/usr/bin/perl
# Members nothing names (docs/CODE_STYLE.md rule 4).
#
#   perl tools/codehealth/unused.pl
#
# Every name declared in the game's own code (a method, a property, a field, a constant) is counted through all the
# project's code, strings included (a builder names a serialized field by a string; an animation event names a
# method). Listed first: names that stand nowhere but at their declaration. Then: names that only tests use.
# What Unity calls by name is left out. A name declared twice (an overload, two classes) hides here: this finds
# the plainly dead, not all of it.
use strict;
use warnings;
use FindBin;
use lib $FindBin::Bin;
use CodeText;

my %unity = map { $_ => 1 } qw(Awake Start Update LateUpdate FixedUpdate OnEnable OnDisable OnDestroy OnValidate Reset
    OnTriggerEnter OnTriggerExit OnTriggerStay OnCollisionEnter OnCollisionExit OnCollisionStay OnAnimatorIK OnAnimatorMove
    OnGUI OnDrawGizmos OnDrawGizmosSelected OnApplicationQuit OnApplicationFocus OnApplicationPause OnRenderObject
    OnWillRenderObject OnBecameVisible OnBecameInvisible OnPreRender OnPostRender OnRenderImage OnTransformParentChanged
    OnTransformChildrenChanged OnRectTransformDimensionsChange OnPointerClick OnPointerDown OnPointerUp OnPointerEnter
    OnPointerExit OnDrag OnBeginDrag OnEndDrag OnScroll OnSelect OnDeselect OnSubmit OnCancel OnMove OnPopulateMesh
    OnAudioFilterRead OnParticleCollision OnJointBreak OnControllerColliderHit Main ToString Equals GetHashCode Dispose
    OnStartClient OnStopClient OnStartServer OnStopServer OnStartNetwork OnStopNetwork OnOwnershipClient OnSpawnServer
    OnDespawnServer OnBeforeSerialize OnAfterDeserialize GetEnumerator MoveNext Current CompareTo);

my (%inGame, %inTests, %declared);
for my $f (CodeText::files()) {
    my $text = CodeText::stripped(CodeText::read_file($f), 1);
    my $counts = CodeText::is_test($f) ? \%inTests : \%inGame;
    $counts->{$1}++ while $text =~ /\b([A-Za-z_]\w*)\b/g;
    next if CodeText::is_test($f);
    my $number = 0;
    for my $line (split /\n/, CodeText::stripped($text, 0)) {
        $number++;
        next unless $line =~ /^\s*(?:\[[^\]]*\]\s*)*((?:(?:public|private|protected|internal|static|readonly|const|virtual|sealed|new|abstract|async|unsafe|volatile|override|extern)\s+)+)([\w<>\[\],\.\?\s\(\)]+?)\s+(\w+)\s*(\(|=|;|\{|=>|$)/;
        my ($modifiers, $type, $name) = ($1, $2, $3);
        next if $modifiers =~ /\boverride\b/ || $unity{$name};
        next if $type =~ /^(class|struct|interface|enum|delegate|event|namespace|return|operator|implicit|explicit)\b/ || $type =~ /\b(operator|class|struct|interface|enum)\b/;
        push @{ $declared{$name} }, CodeText::short($f) . ":$number";
    }
}

my (@dead, @testsOnly);
for my $name (sort keys %declared) {
    my $game = $inGame{$name} // 0;
    my $tests = $inTests{$name} // 0;
    my $declarations = scalar @{ $declared{$name} };
    next if $game > $declarations;
    if ($tests == 0) { push @dead, $name; } else { push @testsOnly, $name; }
}

print scalar(@dead), " names stand nowhere but where they are declared:\n";
print "  $_  (", join(', ', @{ $declared{$_} }), ")\n" for @dead;
print "\n", scalar(@testsOnly), " names are used by tests alone:\n";
print "  $_  (", join(', ', @{ $declared{$_} }), ")  tests: $inTests{$_}\n" for @testsOnly;
