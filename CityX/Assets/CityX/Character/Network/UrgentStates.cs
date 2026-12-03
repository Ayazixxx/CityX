namespace CityX.Character
{
    /// <summary>
    /// Which of the things a body announces by name (<see cref="PlayerAnimationDriver.PlayRemoteState(string)"/>) its copies show as soon as they
    /// hear of them, after whatever it did before, instead of in step with where the copy is shown (docs/MULTIPLAYER_MOVEMENT.md, "In step").
    /// They are the ones a player answers, or is answered by: an enemy's tell (shown late, it would leave less time to act on it), a blow met by
    /// a guard, a parry, and what a blow did to the body (whoever struck it has waited for those a whole trip there and back already). A swing,
    /// a guard going up, a shot or a reload belong to where the body is, and wait.
    /// </summary>
    public static class UrgentStates
    {
        public static bool Has(string stateName) =>
            stateName == AttackGlint.StateName
            || stateName == BlockDeflectEffect.StateName || stateName == BlockDeflectEffect.ClashStateName || SwordStrikes.TryGetDeflect(stateName, out _)
            || stateName == FistGuard.HitName || stateName == FistGuard.ParryName || stateName == SwordStrikes.ParryName
            || HitReactions.Has(stateName) || HitImpactEffects.TryParse(stateName, out _, out _)
            || stateName == PlayerAnimationDriver.HoboShotName || stateName == PlayerAnimationDriver.HoboStruckName
            || stateName == PlayerAnimationDriver.TalkOverName || stateName == PlayerAnimationDriver.TalkAgainName;
    }
}
