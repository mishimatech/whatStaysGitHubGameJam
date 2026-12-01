using UnityEngine;

public enum EpilogueType { HeldOnToPast, WishedFamilyTogether, MovingOn, Mixed, Empty }

/// <summary>
/// The closing text shown on the ending screen. Edit the wording here, not in code.
/// The game never judges the player's choices; these only reflect them.
/// </summary>
[CreateAssetMenu(menuName = "Ending/Epilogue Texts", fileName = "EpilogueTexts")]
public class EpilogueTexts : ScriptableObject
{
    [Header("Mostly your parents' things")]
    [TextArea(3, 8)] public string heldOnToPast =
        "Most of what you took was theirs. The house will be gone by spring. " +
        "Somewhere in a new place, a drawer will smell like it.";

    [Header("Mostly your brother's or sister's things")]
    [TextArea(3, 8)] public string wishedFamilyTogether =
        "You packed more for the two who left than for yourself. " +
        "You will call them tonight. Or tomorrow. The boxes can wait.";

    [Header("Mostly your own or practical things")]
    [TextArea(3, 8)] public string movingOn =
        "Mostly practical things, mostly yours. The road ahead is lighter than you expected, " +
        "and a little too quiet.";

    [Header("A bit of everyone")]
    [TextArea(3, 8)] public string mixed =
        "A bit of everyone, in the back seat. It will have to be enough to hold the place together.";

    [Header("You took nothing")]
    [TextArea(3, 8)] public string empty =
        "You left with empty hands. The house kept all of it, and it will not be there much longer.";

    public string Get(EpilogueType type)
    {
        switch (type)
        {
            case EpilogueType.HeldOnToPast:         return heldOnToPast;
            case EpilogueType.WishedFamilyTogether: return wishedFamilyTogether;
            case EpilogueType.MovingOn:             return movingOn;
            case EpilogueType.Mixed:                return mixed;
            default:                                return empty;
        }
    }
}
