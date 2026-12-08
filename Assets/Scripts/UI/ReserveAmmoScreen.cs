using KalebGebrehiwot.UGUIExtension;
using UnityEngine;

namespace FlappyRevolver.UI
{
    /// <summary>
    /// Back-up bullet holster on the HUD layer. Initial screen of that layer; hidden during pause and game over.
    /// </summary>
    public sealed class ReserveAmmoScreen : UIScreen
    {
        [SerializeField] private GameObject[] _backUpBullets;

        protected override void OnBeforeEnter()
        {
            RefreshAmmo();
        }

        public void RefreshAmmo()
        {
            int backUpAmmo = GameManager._GameManInstance.playerControlls.backUpAmmo;
            for (int i = 0; i < _backUpBullets.Length; i++)
            {
                _backUpBullets[i].SetActive(i < backUpAmmo);
            }
        }
    }
}
