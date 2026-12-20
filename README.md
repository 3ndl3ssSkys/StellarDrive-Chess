# Chess

![Chess](media/thumbnail.jpg)

# Chess sets you can build on a ship and play with the people on board.


### Don't you always find that traveling can get slightly boring? Well, chess takes that boredom away! Long flights are no longer sit and wait, you can spend that time in a chess match with your friends!

*What this mod has:*
- A chess table, a floor board and a small one-tile board, in the build menu after the bed
- Sit down at White's or Black's end with **F**; anyone standing elsewhere watches
- Full rules: castling, en passant, promotion, stalemate and the fifty-move rule, with legal moves marked
- Free play switches the rules off for a board
- A hard jolt of the ship knocks the pieces over
- The game is saved with the ship

Every player needs this mod, and so does the server.

## Install

The easy way is [Stellar Mod Manager](https://github.com/jollyname/StellarModManager). By hand: install [MelonLoader](https://melonwiki.xyz/) for StellarDrive, then put `Chess.dll` from the [releases](https://github.com/3ndl3ssSkys/StellarDrive-Chess/releases) into the game's `Mods` folder.

Tested on StellarDrive Demo 0.8.3.

## Build it yourself

You need the [.NET SDK](https://dotnet.microsoft.com/download) (8 or newer) and the game with MelonLoader in it. The project uses the game's own DLLs from your copy, so none are included here.

1. Copy `GameDir.props.example` to `GameDir.props` and put your StellarDrive Demo folder in it.
2. Run `dotnet build -c Release`.

The DLL ends up in `bin/Release`.

## Licence

MIT, see [LICENSE](LICENSE).
