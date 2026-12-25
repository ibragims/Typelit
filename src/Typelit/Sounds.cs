using System.Media;

namespace Typelit;

/// <summary>
/// Plays the short sounds for turning transliteration on and off.
/// </summary>
static class Sounds
{
	static SoundPlayer? _on, _off;
	
	/// <summary>
	/// Plays the sound for a change of the status. Failures are only logged.
	/// </summary>
	/// <param name="on">Whether transliteration was turned on.</param>
	public static void Play(bool on){
		try
		{
			var player =(on) ? _on ??= Make(1046) : _off ??= Make(659);
			player.Play();
		}
		catch(Exception ex){ Log.Error("sound", ex); }
	}
	
	/// <summary>
	/// Creates a player with a ready short tone.
	/// </summary>
	/// <param name="hz">Pitch of the tone.</param>
	/// <returns>The loaded player.</returns>
	static SoundPlayer Make(double hz){
		var player = new SoundPlayer(new MemoryStream(Tone(hz, 70)));
		player.Load();
		return player;
	}
	
	/// <summary>
	/// Builds a tone that fades in and out as a mono 16-bit WAV file.
	/// </summary>
	/// <param name="hz">Pitch of the tone.</param>
	/// <param name="ms">Length in milliseconds.</param>
	/// <returns>The contents of the file.</returns>
	static byte[] Tone(double hz, int ms){
		const int rate = 22050;
		int samples = rate * ms / 1000;
		using var mem = new MemoryStream();
		using var w = new BinaryWriter(mem);
		w.Write("RIFF"u8.ToArray());
		w.Write(36 + samples * 2);
		w.Write("WAVEfmt "u8.ToArray());
		w.Write(16);
		w.Write((short)1);
		w.Write((short)1);
		w.Write(rate);
		w.Write(rate * 2);
		w.Write((short)2);
		w.Write((short)16);
		w.Write("data"u8.ToArray());
		w.Write(samples * 2);
		for(int i = 0; i < samples; i++){
			double fade = Math.Min(1.0, Math.Min(i, samples - i) /(rate * 0.008));
			w.Write((short)(Math.Sin(2 * Math.PI * hz * i / rate) * 6000 * fade));
		}
		return mem.ToArray();
	}
}