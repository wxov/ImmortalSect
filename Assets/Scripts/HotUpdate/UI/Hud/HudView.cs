using ImmortalSect.Framework.UI;
using ImmortalSect.Game;
using TMPro;
using UnityEngine;

namespace ImmortalSect.Presentation.UI
{
	/// <summary>
	/// HUD ViewModel：从 GameState 同步属性，值变化时通知视图刷新（数据驱动）。
	/// 轮询发生在 ViewModel 层（SyncFrom），HUD 视图只做「Vm → UI」渲染。
	/// </summary>
	public sealed class HudViewModel : UIViewModel
	{
		private string _sectName = "";
		private string _lingShi = "";
		private string _lingZhi = "";
		private string _reputation = "";
		private string _day = "";
		private string _questTitle = "";

		public string SectName => _sectName;
		public string LingShi => _lingShi;
		public string LingZhi => _lingZhi;
		public string Reputation => _reputation;
		public string Day => _day;
		public string QuestTitle => _questTitle;

		public void SyncFrom(GameState g)
		{
			if (g == null)
				return;
			Set(ref _sectName, "仙门 · " + g.SectLevel + "星");
			Set(ref _lingShi, g.LingShi.ToString());
			Set(ref _lingZhi, g.LingZhi.ToString());
			Set(ref _reputation, g.Reputation.ToString());
			Set(ref _day, "第" + g.Time.Day + "天 · 第" + g.Time.Season + "季");
			Set(ref _questTitle, "引导步骤 " + g.GuideStep + " · 弟子 " + g.DiscipleCount + " · 战力 " + g.SectCombatPower);
		}
	}

	/// <summary>
	/// HUD 视图：绑定 HudViewModel，属性变化自动渲染。
	/// 视图不访问 GameState、不含业务逻辑——所有数据经 ViewModel 注入。
	/// </summary>
	public sealed class HudView : UIView<HudViewModel>
	{
		private TMP_Text _sectName, _lingShi, _lingZhi, _reputation, _day, _questTitle;

		protected override void OnBind()
		{
			_sectName = UINode.Text(this, "SectName");
			_lingShi = UINode.Text(this, "Value_灵石");
			_lingZhi = UINode.Text(this, "Value_灵植");
			_reputation = UINode.Text(this, "Value_声望");
			_day = UINode.Text(this, "Day");
			_questTitle = UINode.Text(this, "Title");
		}

		public override void Refresh()
		{
			if (Vm == null)
				return;
			if (_sectName != null) _sectName.text = Vm.SectName;
			if (_lingShi != null) _lingShi.text = Vm.LingShi;
			if (_lingZhi != null) _lingZhi.text = Vm.LingZhi;
			if (_reputation != null) _reputation.text = Vm.Reputation;
			if (_day != null) _day.text = Vm.Day;
			if (_questTitle != null) _questTitle.text = Vm.QuestTitle;
		}
	}
}
