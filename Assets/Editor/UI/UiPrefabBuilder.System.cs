using UnityEngine;
using ImmortalSect.Presentation.UI;
using ImmortalSect.Framework.UI;

namespace ImmortalSect.EditorTools.UI
{
    internal static partial class UiPrefabBuilder
    {
        private static void BuildSystem(Transform buildRoot)
        {
            BuildConfirmModal(buildRoot);
            BuildPausePanel(buildRoot);
            BuildSettingsPanel(buildRoot);
            BuildMainMenu(buildRoot);
            BuildNewGamePanel(buildRoot);
            BuildSaveSelectPanel(buildRoot);
        }
    }
}
