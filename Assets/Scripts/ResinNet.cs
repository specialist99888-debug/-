using System.Text;

public static class ResinNet
{
    public static string CleanName(string name)
    {
        var result = new StringBuilder(20);
        if (name != null)
            foreach (char c in name)
            {
                if (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_') result.Append(c);
                if (result.Length == 20) break;
            }
        string value = result.ToString().Trim();
        return value.Length > 0 ? value : "Лесоруб";
    }

}
