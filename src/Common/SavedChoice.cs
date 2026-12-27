using System;
using System.Globalization;
using MegaCrit.Sts2.Core.Modding;

namespace CsUi;

/// <summary>One of a few values that the player chose, kept in the storage that the game has for mods.</summary>
internal sealed class SavedChoice(string fileName, float standard, params float[] values)
{
    private float? _value;

    public float Value => _value ??= Load();

    public int Index => Array.IndexOf(values, Value);

    public void Set(int index)
    {
        if (index != Index)
        {
            _value = values[index];
            ModStorage.For("CsUi").WriteText(fileName, values[index].ToString(CultureInfo.InvariantCulture));
        }
    }

    public void Reset() => Set(Array.IndexOf(values, standard));

    private float Load() =>
        float.TryParse(ModStorage.For("CsUi").ReadText(fileName), CultureInfo.InvariantCulture, out float value)
        && Array.IndexOf(values, value) >= 0 ? value : standard;
}
