using System.Text;

namespace Typelit;

/// <summary>
/// Follows the text typed since the caret last moved and finds the words that are finished in it.
/// </summary>
public sealed class WordTracker
{
	const int Limit = 100;
	
	readonly StringBuilder _text = new();
	bool _cut;
	
	/// <summary>
	/// Forgets the text because the caret may be somewhere else. What is typed next counts as a new word.
	/// </summary>
	public void Clear(){ _text.Clear(); _cut = false; }
	
	/// <summary>
	/// Forgets the text and leaves out the rest of the current word, whose beginning is not known.
	/// </summary>
	public void SkipWord(){ _text.Clear(); _cut = true; }
	
	/// <summary>
	/// Follows the Backspace key.
	/// </summary>
	public void Backspace(){
		if(_text.Length > 0) _text.Length--;
		else _cut = true;
	}
	
	/// <summary>
	/// Follows a change to the text before the caret.
	/// </summary>
	/// <param name="backspaces">Number of characters that were deleted.</param>
	/// <param name="text">Text that was inserted after that.</param>
	/// <returns>The word that this change finished, or null when there is none to check.</returns>
	public string? Type(int backspaces, string text){
		_text.Length -= Math.Min(backspaces, _text.Length);
		_text.Append(text);
		if(_text.Length > Limit){
			_text.Remove(0, _text.Length - Limit);
			_cut = true;
		}
		if(text.Length == 0 || InWord(text[^1])) return null;
		int end = _text.Length - 1, start = end;
		while(start > 0 && InWord(_text[start - 1])) start--;
		if(start == 0 && _cut) return null;
		var word = _text.ToString(start, end - start).Trim('-');
		return(Checkable(word)) ? word : null;
	}
	
	/// <summary>
	/// Finds the only word in a selected text.
	/// </summary>
	/// <param name="text">Selected text, which can have spaces and signs around the word.</param>
	/// <returns>The text before the word, the word and the text after it, or null when there is no word, more than one word or a line break.</returns>
	public static(string Before, string Word, string After)? Single(string text){
		int start = 0, end = text.Length;
		while(start < end && !char.IsLetterOrDigit(text[start])) start++;
		while(end > start && !char.IsLetterOrDigit(text[end - 1])) end--;
		var word = text[start..end];
		return(word.Length > 0 && word.All(InWord) && !text.Any(char.IsControl)) ? (text[..start], word, text[end..]) : null;
	}
	
	/// <summary>
	/// Tells whether a character belongs to a word rather than separating words.
	/// </summary>
	/// <param name="c">Character to check.</param>
	/// <returns>True for letters, digits, the hyphen, the underscore and the at sign.</returns>
	static bool InWord(char c) => char.IsLetterOrDigit(c) || c is '-' or '_' or '@';
	
	/// <summary>
	/// Tells whether the spelling of a word can be checked. Single letters, abbreviations in capitals and words with digits, signs or Latin letters cannot.
	/// </summary>
	/// <param name="word">Word to check.</param>
	/// <returns>True when a dictionary may know the word.</returns>
	static bool Checkable(string word) =>
		word.Length > 1 && word.All(c => c == '-' ||(char.IsLetter(c) && c > '\u024F')) && word != word.ToUpperInvariant();
}