using System;
using UnityEngine;

namespace Ember.Quality.DepthRule
{
    public enum DepthBand
    {
        Ground = -3,
        Shadow = -2,
        Back = -1,
        Actor = 0,
        Front = 1,
        Fx = 2,
        Ui = 3
    }

    public static class DepthRule
    {
        public const int ActorBaseOrder = 5000;
        public const float ProjectionAngleRadians = 0.72f;
        public const float OrdersPerProjectedUnit = 100f;
        public const float DeclaredYResolution = 0.1f;
        public const float DeclaredMinEffectiveY = -180f;
        public const float DeclaredMaxEffectiveY = 245f;

        public static int Order(
            float feetWorldY,
            DepthBand band = DepthBand.Actor,
            float footOffset = 0f)
        {
            if (!Enum.IsDefined(typeof(DepthBand), band))
                throw new ArgumentOutOfRangeException(nameof(band), band, "Nieznane pasmo głębi");

            var actorOrder = ActorBaseOrder -
                             Mathf.RoundToInt(
                                 (feetWorldY + footOffset) /
                                 Mathf.Sin(ProjectionAngleRadians) *
                                 OrdersPerProjectedUnit);
            return actorOrder + (int)band;
        }
    }
}
