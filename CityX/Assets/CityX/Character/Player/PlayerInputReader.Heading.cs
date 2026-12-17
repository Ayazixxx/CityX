namespace CityX.Character
{
    // THE BODY TURNS AND WALKS WHERE THE KEYS POINT (owner, 2026-11-28; MoveHeading has the rule for which way they point). Not while something
    // has the body face the camera or a target: locked on ("when you are locked onto an enemy however, then it moves just like it does now the
    // side shuffle facing forward when you press a and d and the walking backwards when holding s while facing forward"), a sword's or a fist's
    // swing or guard (each aims where it was asked to), a shield held up, a gun aimed, a spell being cast. There the keys strafe and back up as
    // before. (PlayerLocomotion too keeps a body facing the camera while it aims, casts or throws, whatever this says.)
    public sealed partial class PlayerInputReader
    {
        private readonly MoveHeading _heading = new MoveHeading();

        /// <summary>The yaw the movement keys are read from now: where the camera looked when they were pressed, or the camera's (W, W+A, W+D, a lock).</summary>
        private float KeysReadFrom(float cameraYaw) => _heading.Held ? _heading.HeldYaw : cameraYaw;

        private bool TurnsToWalk()
        {
            if (_orbitCamera != null && _orbitCamera.IsLockedOn)
            {
                return false;
            }
            if (_isAimingGun || IsCastingSpell || AnOwnAbilityFacesTheCrosshair || (_vitals != null && _vitals.ShieldRaised))
            {
                return false;
            }
            SoulsSwordCombat souls = SoulsSword;
            if (souls != null && souls.IsEquipped && (souls.IsCommitted || souls.IsBlocking))
            {
                return false;
            }
            return _melee == null || (!_melee.IsSwinging && !_melee.IsGuarding);
        }
    }
}
