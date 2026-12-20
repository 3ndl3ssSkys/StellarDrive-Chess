using FishNet.Broadcast;

namespace Chess
{
	public struct ChessMsg : IBroadcast
	{
		public byte Kind;

		public uint Ship;

		public ushort Part;

		public string Text;
	}
}
