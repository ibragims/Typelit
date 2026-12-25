namespace Typelit;

/// <summary>
/// Finds the word to look up in a selected text.
/// </summary>
public static class SelectedWord
{
	/// <summary>
	/// Finds the only word in a selected text.
	/// </summary>
	/// <param name="text">Selected text, which can have spaces and signs around the word.</param>
	/// <returns>The text before the word, the word and the text after it, or null when there is no word, more than one word or a line break.</returns>
	public static(string Before, string Word, string After)? Find(string text){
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
}