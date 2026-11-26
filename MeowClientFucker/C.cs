using System;

namespace MeowClientFucker;

internal static class C
{
	public static void W(ConsoleColor P_0, string P_1, bool P_2 = true)
	{
		Console.ForegroundColor = P_0;
		if (P_2)
		{
			Console.WriteLine(P_1);
		}
		else
		{
			Console.Write(P_1);
		}
		Console.ResetColor();
	}
}
