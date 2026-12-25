using System.Runtime.InteropServices;
using System.Text;

namespace Typelit;

/// <summary>
/// Tells AZERTY, QWERTY and QWERTZ keyboards apart.
/// </summary>
static class KeyboardKinds
{
	const uint ScanQ = 0x10, ScanY = 0x15, MAPVK_VSC_TO_VK = 1;
	static readonly Dictionary<IntPtr, string> Cache = new();
	
	/// <summary>
	/// Translates between scan codes and virtual key codes for a Windows layout.
	/// </summary>
	/// <param name="code">Code to translate.</param>
	/// <param name="mapType">Direction of the translation.</param>
	/// <param name="hkl">Windows layout to use.</param>
	/// <returns>The translated code, or zero when there is none.</returns>
	[DllImport("user32.dll")] static extern uint MapVirtualKeyEx(uint code, uint mapType, IntPtr hkl);
	
	/// <summary>
	/// Returns the keyboard kind of a Windows layout and remembers it.
	/// </summary>
	/// <param name="hkl">Windows layout to check.</param>
	/// <returns>AZERTY, QWERTY or QWERTZ, or an empty string for another keyboard.</returns>
	public static string Of(IntPtr hkl){
		lock(Cache){
			if(Cache.TryGetValue(hkl, out var kind)) return kind;
			kind = Detect(hkl);
			Cache[hkl] = kind;
			return kind;
		}
	}
	
	/// <summary>
	/// Works out the keyboard kind from the letters on two keys.
	/// </summary>
	/// <param name="hkl">Windows layout to check.</param>
	/// <returns>AZERTY, QWERTY or QWERTZ, or an empty string for another keyboard.</returns>
	static string Detect(IntPtr hkl){
		var q = CharAt(ScanQ, hkl);
		if(q == 'a') return "AZERTY";
		if(q != 'q') return "";
		return(CharAt(ScanY, hkl) == 'z') ? "QWERTZ" : "QWERTY";
	}
	
	/// <summary>
	/// Finds the character that a physical key types without modifiers.
	/// </summary>
	/// <param name="scan">Scan code of the key.</param>
	/// <param name="hkl">Windows layout to use.</param>
	/// <returns>The character in lower case, or null when the key does not type exactly one character.</returns>
	static char? CharAt(uint scan, IntPtr hkl){
		var vk = MapVirtualKeyEx(scan, MAPVK_VSC_TO_VK, hkl);
		if(vk == 0) return null;
		var buf = new StringBuilder(8);
		int r = Native.ToUnicodeEx(vk, scan, new byte[256], buf, buf.Capacity, 4, hkl);
		return(r == 1) ? char.ToLowerInvariant(buf[0]) : null;
	}
}