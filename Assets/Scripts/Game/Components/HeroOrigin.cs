namespace ImmortalSect.Game.Components
{
    /// <summary>主角出身（新游戏设置）：灵根五行 / 资质 / 身份。战斗与表现读取。</summary>
    public struct HeroOrigin
    {
        public string Element;   // metal/wood/water/fire/earth
        public string Quality;   // heaven/single/double/triple/mixed
        public string Identity;  // loose/clan/descendant
    }
}
