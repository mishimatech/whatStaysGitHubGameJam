using UnityEngine;

public enum SurfaceType { Wood, Tile, Grass, Concrete }

/// <summary>
/// Put this on a floor object (or its parent) to say what it sounds like to walk on.
/// Floors without it use the Footsteps default surface.
/// </summary>
public class FootstepSurface : MonoBehaviour
{
    public SurfaceType surface = SurfaceType.Wood;
}
