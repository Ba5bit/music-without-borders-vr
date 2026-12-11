using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MusicWithoutBorders
{
    /// <summary>Which stage pad an instrument belongs to: KR (red, rhythm), KZ (teal, harmony), VN (violet, melody).</summary>
    public class MuseumInstrument : MonoBehaviour
    {
        public string padId = "KZ";
        public string displayName = "Dombra";
        public string country = "Kazakhstan";
    }
}
