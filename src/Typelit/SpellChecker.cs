using System.IO.Compression;
using WeCantSpell.Hunspell;

namespace Typelit;

/// <summary>
/// Checks words against a downloaded dictionary and finds the right spelling of unknown ones.
/// </summary>
sealed class SpellChecker
{
	const string Doubled = "бвгджзйклмнпрстфхцчшщ";
	const string Softened = "аоуяюе";
	const string Ejective = "гкптхцч";
	const int ShortWord = 4;
	const char Palochka = '\u04CF';
	const char TypedPalochka = '\u04C0';
	static readonly string[] Alike = { "ао", "еи", "еэ", "яе", "яи", "ыи", "ьъ", "зс", "дт", "бп", "гк", "вф", "шщ", "жш", "оё" };
	
	readonly WordList _words;
	readonly bool _partial, _palochka;
	
	/// <summary>
	/// Creates a checker for a word list.
	/// </summary>
	/// <param name="words">Words to check against.</param>
	/// <param name="partial">Whether many correct words are missing from them.</param>
	SpellChecker(WordList words, bool partial){
		_words = words;
		_partial = partial;
		_palochka = words.Affix.TryString.Contains(Palochka);
	}
	
	/// <summary>
	/// Reads a dictionary file. This takes about half a second.
	/// </summary>
	/// <param name="path">Path of the ZIP file with the .dic and .aff files.</param>
	/// <param name="partial">Whether many correct words are missing from the dictionary.</param>
	/// <returns>The checker.</returns>
	/// <exception cref="IOException">The file cannot be read.</exception>
	/// <exception cref="InvalidDataException">The file is damaged or a part is missing.</exception>
	public static SpellChecker Load(string path, bool partial){
		using var zip = new ZipArchive(new MemoryStream(File.ReadAllBytes(path)));
		using var words = Part(zip, ".dic");
		using var rules = Part(zip, ".aff");
		return new SpellChecker(WordList.CreateFromStreams(words, rules), partial);
	}
	
	/// <summary>
	/// Unpacks a part of a dictionary file into memory.
	/// </summary>
	/// <param name="zip">The opened dictionary file.</param>
	/// <param name="extension">File extension of the part.</param>
	/// <returns>The contents, ready to be read from the start.</returns>
	/// <exception cref="InvalidDataException">There is no such part.</exception>
	static MemoryStream Part(ZipArchive zip, string extension){
		var entry = zip.Entries.FirstOrDefault(e => e.Name.EndsWith(extension, StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidDataException(extension);
		var copy = new MemoryStream();
		using(var part = entry.Open()) part.CopyTo(copy);
		copy.Position = 0;
		return copy;
	}
	
	/// <summary>
	/// Tells whether a word is spelled correctly.
	/// </summary>
	/// <param name="word">Word to check.</param>
	/// <returns>True when the dictionary knows the word.</returns>
	public bool Knows(string word) => _words.Check(word.Replace(TypedPalochka, Palochka));
	
	/// <summary>
	/// Finds the most likely right spellings of an unknown word, or the words similar to a known one. Words that sound the same come first, and a dictionary that lacks many words gives only those unless a wide search is asked for.
	/// </summary>
	/// <param name="word">Word to compare with.</param>
	/// <param name="count">Largest number of spellings to return.</param>
	/// <param name="wide">Whether to add words that only look similar in any dictionary.</param>
	/// <returns>The spellings, the most likely one first; the list is empty when nothing is similar.</returns>
	public List<string> Suggest(string word, int count, bool wide = false){
		bool capitals = word.Length > 1 && word == word.ToUpperInvariant();
		word = word.Replace(TypedPalochka, Palochka);
		var lower = word.ToLowerInvariant();
		var near =((wide) ? VowelEdits(lower).Concat(Edits(lower)) : Edits(lower)).Prepend(lower).Distinct().ToList();
		var found = near.Select(Known).OfType<string>().Where(w => !w.Equals(word, StringComparison.OrdinalIgnoreCase)).ToList();
		if(found.Count == 0 &&(!_partial || wide || word.Length > ShortWord)) found = near.SelectMany(Edits).Distinct().Select(Known).OfType<string>().ToList();
		return found.Concat((_partial && !wide) ? Array.Empty<string>() : _words.Suggest(word).Where(w => !_partial || !IsSplit(w, word))).Select(w =>(capitals) ? w.ToUpperInvariant() : (char.IsUpper(word[0])) ? Capital(w) : w).Where(w => w != word).DistinctBy(w => w.Replace('ё', 'е')).Take(count).Select(w => w.Replace(Palochka, TypedPalochka)).ToList();
	}
	
	/// <summary>
	/// Tells whether a suggestion only cuts the word in two.
	/// </summary>
	/// <param name="suggestion">Suggested spelling.</param>
	/// <param name="word">Unknown word.</param>
	/// <returns>True when the suggestion has a space, or a hyphen that the word does not have.</returns>
	static bool IsSplit(string suggestion, string word) => suggestion.Contains(' ') ||(suggestion.Contains('-') && !word.Contains('-'));
	
	/// <summary>
	/// Looks up a word in lower case, also as a name.
	/// </summary>
	/// <param name="word">Word in lower case.</param>
	/// <returns>The word as the dictionary writes it, or null when it is unknown.</returns>
	string? Known(string word){
		if(word.Length == 0) return null;
		if(Knows(word)) return word;
		var name = Capital(word);
		return(Knows(name)) ? name : null;
	}
	
	/// <summary>
	/// Gives a word a capital first letter.
	/// </summary>
	/// <param name="word">Word of at least one letter.</param>
	/// <returns>The word with its other letters unchanged.</returns>
	static string Capital(string word) => char.ToUpperInvariant(word[0]) + word[1..];
	
	/// <summary>
	/// Lists the texts in which one letter о or а of a word is written as the Ingush оа, or the other way round.
	/// </summary>
	/// <param name="word">Word in lower case.</param>
	/// <returns>The texts, which need not be real words; none for a language without the palochka.</returns>
	IEnumerable<string> VowelEdits(string word){
		for(int i = 0; _palochka && i < word.Length; i++){
			if(word[i] == 'о' && i + 1 < word.Length && word[i + 1] == 'а'){
				yield return word.Remove(i, 1);
				yield return word.Remove(i + 1, 1);
			}
			else if(word[i] is 'о' or 'а') yield return word[..i] + "оа" + word[(i + 1)..];
		}
	}
	
	/// <summary>
	/// Lists the texts that differ from a word by one mistake of the ear: a letter that sounds alike, a missing or needless soft sign, a wrongly single or double consonant or, in languages that write it, a missing or needless palochka or short i.
	/// </summary>
	/// <param name="word">Word in lower case.</param>
	/// <returns>The texts, which need not be real words and can repeat.</returns>
	IEnumerable<string> Edits(string word){
		if(_palochka && word.Length > 0 && "аеиоуэюя".Contains(word[0])) yield return Palochka + word;
		for(int i = 0; i < word.Length; i++){
			char c = word[i];
			foreach(var pair in Alike){
				int at = pair.IndexOf(c);
				if(at >= 0) yield return word[..i] + pair[1 - at] + word[(i + 1)..];
			}
			if(c is 'ь' or 'ъ' or Palochka ||(i > 0 && c == word[i - 1])) yield return word.Remove(i, 1);
			if(_palochka && Softened.Contains(c)) yield return word.Insert(i + 1, "ь");
			if(_palochka && Ejective.Contains(c)) yield return word.Insert(i + 1, Palochka.ToString());
			if(_palochka && c == 'к'){
				yield return word.Insert(i + 1, "ъ");
				yield return word.Insert(i + 1, "х");
			}
			if(_palochka && c == 'и') yield return word.Insert(i + 1, "й");
			if(_palochka && i > 0 &&(word[i - 1], c) is('к', 'х') or('и', 'й')) yield return word.Remove(i, 1);
			if(!Doubled.Contains(c)) continue;
			yield return word.Insert(i + 1, "ь");
			yield return word.Insert(i, c.ToString());
		}
	}
}