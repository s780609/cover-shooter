namespace CoverShooter.Core
{
    /// <summary>
    /// 決定「按住」算不算數。指標離開視窗或失去焦點就視為放開，
    /// 而且要真的放開再按一次才會恢復，避免卡在探頭狀態。
    /// </summary>
    public class PointerGate
    {
        private bool blocked;

        /// <summary>每次更新呼叫一次，回傳是否視為按住。</summary>
        public bool Update(bool pressed, bool inside)
        {
            if (!pressed)
                blocked = false;
            else if (!inside)
                blocked = true;
            return pressed && !blocked;
        }

        /// <summary>失去焦點、分頁切走或畫面暫停時呼叫。</summary>
        public void Lose() => blocked = true;
    }
}
