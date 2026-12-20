using System.Collections.Generic;
using Chess.Common;
using Players.Interface.Model;

namespace Chess
{
	public class ChessClockControl : ModPartInteraction
	{
		private static readonly Dictionary<string, List<PartInteractionConfig>> _cfg = new Dictionary<string, List<PartInteractionConfig>>();

		public string Action => ActionOf(base.gameObject.name);

		public override IReadOnlyCollection<PartInteractionConfig> Interactions
		{
			get
			{
				string action = Action;
				if (!_cfg.TryGetValue(action, out var value))
				{
					Dictionary<string, List<PartInteractionConfig>> cfg = _cfg;
					List<PartInteractionConfig> obj = new List<PartInteractionConfig>
					{
						PartKit.Interact(LabelOf(action)),
						PartKit.PickUp()
					};
					value = obj;
					cfg[action] = obj;
				}
				return value;
			}
		}

		public override float DetectionDistance => 2.6f;

		public static string ActionOf(string name)
		{
			return name switch
			{
				"ClockButton0" => "a", 
				"ClockButton1" => "b", 
				"ClockPause" => "pause", 
				"ClockMin" => "min", 
				"ClockInc" => "inc", 
				_ => "", 
			};
		}

		public static string LabelOf(string action)
		{
			switch (action)
			{
			case "a":
			case "b":
				return "Press clock";
			case "pause":
				return "Pause / resume clock";
			case "min":
				return "Clock: change minutes";
			case "inc":
				return "Clock: change seconds added";
			default:
				return "Chess clock";
			}
		}

		public override bool Interact(InteractionType type)
		{
			switch (type)
			{
			case InteractionType.PickUp:
				return PickUpThis();
			default:
				return false;
			case InteractionType.Interact:
				ChessView.ClockAct(base.Context, Action);
				return true;
			}
		}
	}
}
