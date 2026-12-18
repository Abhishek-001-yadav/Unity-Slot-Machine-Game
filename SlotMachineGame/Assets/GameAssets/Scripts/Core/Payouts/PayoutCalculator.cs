using System;

public struct PayoutResult
{
    public bool isWin;
    public bool isJackpot;
    public int winAmount;
    public string message;
    public SlotSymbolType? matchedSymbol;
    public bool[] winningReels;
}

public static class PayoutCalculator
{
    public static PayoutResult Evaluate(int[] resultIndices, SlotSymbolData[] symbols, int betAmount)
    {
        var result = new PayoutResult
        {
            isWin = false,
            isJackpot = false,
            winAmount = 0,
            message = "TRY AGAIN!",
            matchedSymbol = null,
            winningReels = new bool[3]
        };

        if (resultIndices == null || resultIndices.Length < 3 || symbols == null || symbols.Length == 0 || betAmount <= 0)
        {
            return result;
        }

        int r0 = resultIndices[0];
        int r1 = resultIndices[1];
        int r2 = resultIndices[2];

        if (!IsValidIndex(r0, symbols.Length) || !IsValidIndex(r1, symbols.Length) || !IsValidIndex(r2, symbols.Length))
        {
            return result;
        }

        // Three of a kind
        if (r0 == r1 && r1 == r2)
        {
            SlotSymbolData symbol = symbols[r0];
            int multiplier = Math.Max(0, symbol.threeOfAKindMultiplier);
            if (multiplier > 0)
            {
                result.isWin = true;
                result.isJackpot = symbol.symbolType == SlotSymbolType.Seven;
                result.winAmount = betAmount * multiplier;
                result.matchedSymbol = symbol.symbolType;
                result.winningReels[0] = true;
                result.winningReels[1] = true;
                result.winningReels[2] = true;
                result.message = result.isJackpot
                    ? $"JACKPOT! 3x {symbol.displayName.ToUpperInvariant()}  +{result.winAmount}G"
                    : $"WIN! 3x {symbol.displayName.ToUpperInvariant()}  +{result.winAmount}G";
                return result;
            }
        }

        // Two of a kind (e.g., 2x Cherry)
        int pairIndex = -1;
        bool w0 = false, w1 = false, w2 = false;

        if (r0 == r1 && symbols[r0].twoOfAKindMultiplier > 0)
        {
            pairIndex = r0;
            w0 = true;
            w1 = true;
        }
        else if (r1 == r2 && symbols[r1].twoOfAKindMultiplier > 0)
        {
            pairIndex = r1;
            w1 = true;
            w2 = true;
        }
        else if (r0 == r2 && symbols[r0].twoOfAKindMultiplier > 0)
        {
            pairIndex = r0;
            w0 = true;
            w2 = true;
        }

        if (pairIndex >= 0)
        {
            SlotSymbolData symbol = symbols[pairIndex];
            result.isWin = true;
            result.isJackpot = false;
            result.winAmount = betAmount * symbol.twoOfAKindMultiplier;
            result.matchedSymbol = symbol.symbolType;
            result.winningReels[0] = w0;
            result.winningReels[1] = w1;
            result.winningReels[2] = w2;
            result.message = $"WIN! 2x {symbol.displayName.ToUpperInvariant()}  +{result.winAmount}G";
        }

        return result;
    }

    private static bool IsValidIndex(int index, int length)
    {
        return index >= 0 && index < length;
    }
}
