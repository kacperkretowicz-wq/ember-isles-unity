using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ember.Quality.DepthRule
{
    // One owner for plan renderer ordering. World depth uses the same formula as CozyWorldDepth;
    // ground planes and local sprite layers are explicit separate domains, never arbitrary world orders.
    public static class SceneDepth
    {
        public static void Ground(Renderer renderer,int plane)
        {
            if(plane < -5001 || plane > -3990) throw new ArgumentOutOfRangeException(nameof(plane));
            renderer.sortingOrder=plane;
        }
        public static void Local(Renderer renderer,int layer)
        {
            if(layer < -2 || layer > 2) throw new ArgumentOutOfRangeException(nameof(layer));
            renderer.sortingOrder=layer;
        }
        public static void World(Renderer renderer,float feetY,int offset=0)
        {
            renderer.sortingOrder=DepthRule.Order(feetY)+offset;
        }
        public static void Actor(SortingGroup group,float feetY)=>group.sortingOrder=DepthRule.Order(feetY);
        // Test perturbation restores the exact previous value in the same centralized owner.
        public static void Restore(SortingGroup group,int capturedOrder)=>group.sortingOrder=capturedOrder;
    }
}
