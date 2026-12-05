using System.Globalization;
using System.Text;

namespace WarSkylinesII.UI
{
	internal static class UiJsonText
	{
		internal static string Number(float value)
		{
			if (!float.IsNaN(value) && !float.IsInfinity(value))
			{
				return value.ToString("0.0", CultureInfo.InvariantCulture);
			}
			return "0.0";
		}

		internal static string Escape(string value)
		{
			if (string.IsNullOrEmpty(value))
			{
				return string.Empty;
			}
			StringBuilder stringBuilder = new StringBuilder(value.Length);
			foreach (char c in value)
			{
				if (c == '"' || c == '\\')
				{
					stringBuilder.Append('\\').Append(c);
				}
				else if (c < ' ')
				{
					StringBuilder stringBuilder2 = stringBuilder.Append("\\u");
					int num = c;
					stringBuilder2.Append(num.ToString("x4", CultureInfo.InvariantCulture));
				}
				else
				{
					stringBuilder.Append(c);
				}
			}
			return stringBuilder.ToString();
		}
	}
}
