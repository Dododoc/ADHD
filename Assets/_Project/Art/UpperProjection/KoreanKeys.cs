using System.Text;

// Standard Korean two-set keyboard. Used only when the visitor explicitly selects this input mode.
internal static class KoreanKeys
{
    const string Initial = "rRseEfaqQtTdwWczxvg";
    const string Final = "|r|R|rt|s|sw|sg|e|f|fr|fa|fq|ft|fx|fv|fg|a|q|qt|t|T|d|w|c|z|x|v|g";
    static readonly string[] Finals = Final.Split('|');
    static readonly string[] Vowels = "k|o|i|O|j|p|u|P|h|hk|ho|hl|y|n|nj|np|nl|b|m|ml|l".Split('|');
    const string SingleVowels = "koiOjpuPhynbml";
    static int Vowel(string s, int i)
    {
        if(i >= s.Length || SingleVowels.IndexOf(s[i]) < 0) return -1;
        if(i+1<s.Length)
        {
            int pair = System.Array.IndexOf(Vowels,s.Substring(i,2));
            if(pair>=0) return pair;
        }
        return System.Array.IndexOf(Vowels,s[i].ToString());
    }
    public static string Compose(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return "";
        var normalized = raw.ToCharArray();
        for(int n=0;n<normalized.Length;n++)
            if(normalized[n]>='A' && normalized[n]<='Z' && "REQTWOP".IndexOf(normalized[n])<0)
                normalized[n]=char.ToLowerInvariant(normalized[n]);
        string keys = new string(normalized);
        var result = new StringBuilder();
        const string initials = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";
        const string vowels = "ㅏㅐㅑㅒㅓㅔㅕㅖㅗㅘㅙㅚㅛㅜㅝㅞㅟㅠㅡㅢㅣ";
        for(int i=0;i<keys.Length;)
        {
            int first = Initial.IndexOf(keys[i]);
            if(first<0)
            {
                int lone=Vowel(keys,i);
                if(lone<0){result.Append(raw[i++]);continue;}
                result.Append(vowels[lone]);i+=Vowels[lone].Length;continue;
            }
            i++;
            int middle=Vowel(keys,i);
            if(middle<0){result.Append(initials[first]);continue;}
            i+=Vowels[middle].Length;
            int last=0;
            if(i<keys.Length && Vowel(keys,i+1)<0)
            {
                int candidate=System.Array.IndexOf(Finals,keys[i].ToString());
                if(candidate>0)
                {
                    last=candidate;i++;
                    if(i<keys.Length && Vowel(keys,i+1)<0)
                    {
                        int pair=System.Array.IndexOf(Finals,keys.Substring(i-1,2));
                        if(pair>0){last=pair;i++;}
                    }
                }
            }
            result.Append((char)(0xAC00+(first*21+middle)*28+last));
        }
        return result.ToString();
    }
}
