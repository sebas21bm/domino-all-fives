using System;

namespace DominoAllFives.BusinessLogic.Gameplay
{
    internal sealed class Tile
    {
        public const int MaximumPips = 6;

        public int TileId { get; }
        public int FirstValue { get; }
        public int SecondValue { get; }
        public SpecialPower SpecialPower { get; }

        public bool IsDouble
        {
            get
            {
                return FirstValue == SecondValue;
            }
        }

        public int TotalPips
        {
            get
            {
                return FirstValue + SecondValue;
            }
        }

        public Tile(int tileId, int firstValue, int secondValue, SpecialPower specialPower)
        {
            if (tileId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(tileId));
            }

            if (firstValue < 0 || firstValue > MaximumPips)
            {
                throw new ArgumentOutOfRangeException(nameof(firstValue));
            }

            if (secondValue < 0 || secondValue > MaximumPips)
            {
                throw new ArgumentOutOfRangeException(nameof(secondValue));
            }

            if (!Enum.IsDefined(typeof(SpecialPower), specialPower))
            {
                throw new ArgumentOutOfRangeException(nameof(specialPower));
            }

            TileId = tileId;
            FirstValue = firstValue;
            SecondValue = secondValue;
            SpecialPower = specialPower;
        }

        public bool Matches(int value)
        {
            return FirstValue == value || SecondValue == value;
        }

        public int GetOtherValue(int value)
        {
            if (!Matches(value))
            {
                throw new MatchRuleException(MatchIssue.InvalidPlacement);
            }

            if (FirstValue == value)
            {
                return SecondValue;
            }

            return FirstValue;
        }
    }
}
