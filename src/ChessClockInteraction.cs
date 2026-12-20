using System.Collections.Generic;
using Chess.Common;
using Players.Interface.Model;

namespace Chess
{
	public class ChessClockInteraction : ModPartInteraction
	{
		private static List<PartInteractionConfig> _cfg;

		public override IReadOnlyCollection<PartInteractionConfig> Interactions
		{
			get
			{
				object obj = _cfg;
				if (obj == null)
				{
					obj = new List<PartInteractionConfig> { PartKit.PickUp() };
					_cfg = (List<PartInteractionConfig>)obj;
				}
				return (IReadOnlyCollection<PartInteractionConfig>)obj;
			}
		}

		public override float DetectionDistance => 2.6f;

		public override bool Interact(InteractionType type)
		{
			if (type == InteractionType.PickUp)
			{
				return PickUpThis();
			}
			return false;
		}
	}
}
