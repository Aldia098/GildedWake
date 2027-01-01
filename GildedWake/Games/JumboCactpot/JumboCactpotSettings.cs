using System;

namespace Saucy.JumboCactpot;

public enum JumboCactpotNumberMode
{
    Random,
    Specific,
}

[Serializable]
public class JumboCactpotSettings
{
    public JumboCactpotNumberMode NumberMode { get; set; } = JumboCactpotNumberMode.Random;

    public int TicketCount { get; set; } = 3;

    internal int Limit => Math.Clamp(TicketCount, 1, 3);
    private readonly int[] rolled = new int[3] { -1, -1, -1 };

    internal void Roll()
    {
        for (int i = 0; i < 3; ++i) rolled[i] = Random.Shared.Next(10000);
    }

    internal bool TryNumber(int index, out int number)
    {
        number = 0;
        if (index < 0 || index >= Limit) return false;
        var text = GetTicketNumber(index);
        // Preserve the old explicit blank = random convention. Never silently
        // turn an unfinished four-digit edit into a random purchase.
        if (NumberMode == JumboCactpotNumberMode.Specific && !string.IsNullOrWhiteSpace(text))
            return TryParseTicketNumber(text, out number);
        if (rolled[index] < 0) rolled[index] = Random.Shared.Next(10000);
        number = rolled[index];
        return true;
    }

    internal bool Valid()
    {
        for (int i = 0; i < Limit; ++i)
            if (!TryNumber(i, out _)) return false;
        return true;
    }

    public string Ticket1Number { get; set; } = string.Empty;

    public string Ticket2Number { get; set; } = string.Empty;

    public string Ticket3Number { get; set; } = string.Empty;

    public string GetTicketNumber(int ticketIndex) =>
        ticketIndex switch
        {
            0 => Ticket1Number,
            1 => Ticket2Number,
            2 => Ticket3Number,
            _ => string.Empty,
        };

    public static bool TryParseTicketNumber(string? text, out int number)
    {
        number = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        text = text.Trim();
        if (text.Length != 4)
        {
            return false;
        }

        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] is < '0' or > '9')
            {
                return false;
            }
        }

        return int.TryParse(text, out number) && number is >= 0 and <= 9999;
    }
}
