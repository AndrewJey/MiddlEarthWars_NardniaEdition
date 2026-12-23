using System;

namespace Middlearth.Domain
{
    public enum MoveLimit
    {
        None,

        /// <summary>Maximum advance: the fighters are already face to face.</summary>
        FaceToFace,

        /// <summary>Maximum retreat: the fighters are already as far apart as the rules allow.</summary>
        MaxDistance,

        /// <summary>End of the battlefield: there is no ground left behind the fighter.</summary>
        FieldEdge
    }

    /// <summary>
    /// The battlefield as a row of cells. Side 0 starts on the left and side 1 on the right.
    /// Distance is the number of free cells between both fighters, exactly as in the original rules
    /// (0 = melee, starts at 2, never above 3). The field edges are the additional space limit.
    /// </summary>
    public sealed class Arena
    {
        public const int DefaultCells = 8;
        public const int DefaultStartDistance = 2;
        public const int DefaultMaxDistance = 3;

        private readonly int[] _cell = new int[2];

        public Arena(int cells = DefaultCells, int startDistance = DefaultStartDistance, int maxDistance = DefaultMaxDistance)
        {
            if (startDistance < 0 || startDistance > maxDistance)
            {
                throw new ArgumentOutOfRangeException(nameof(startDistance));
            }

            if (cells < startDistance + 2)
            {
                throw new ArgumentOutOfRangeException(nameof(cells), "The field must fit both fighters.");
            }

            Cells = cells;
            MaxDistance = maxDistance;
            _cell[0] = (cells - startDistance - 2) / 2;
            _cell[1] = _cell[0] + startDistance + 1;
        }

        private Arena(int cells, int maxDistance, int cell0, int cell1)
        {
            Cells = cells;
            MaxDistance = maxDistance;
            _cell[0] = cell0;
            _cell[1] = cell1;
        }

        /// <summary>Puts the fighters back where a saved battle left them, if the field allows it.</summary>
        public static bool TryPlace(int cells, int maxDistance, int cell0, int cell1, out Arena arena)
        {
            var valid = cell0 >= 0 && cell1 < cells && cell1 > cell0 && cell1 - cell0 - 1 <= maxDistance;
            arena = valid ? new Arena(cells, maxDistance, cell0, cell1) : null;
            return valid;
        }

        public int Cells { get; }
        public int MaxDistance { get; }
        public int Distance => _cell[1] - _cell[0] - 1;

        public int CellOf(int side) => _cell[side];

        public MoveLimit AdvanceLimit() => Distance <= 0 ? MoveLimit.FaceToFace : MoveLimit.None;

        public MoveLimit RetreatLimit(int side)
        {
            if (side == 0 ? _cell[0] <= 0 : _cell[1] >= Cells - 1)
            {
                return MoveLimit.FieldEdge;
            }

            return Distance >= MaxDistance ? MoveLimit.MaxDistance : MoveLimit.None;
        }

        public MoveLimit Advance(int side)
        {
            var limit = AdvanceLimit();
            if (limit == MoveLimit.None)
            {
                _cell[side] += side == 0 ? 1 : -1;
            }

            return limit;
        }

        public MoveLimit Retreat(int side)
        {
            var limit = RetreatLimit(side);
            if (limit == MoveLimit.None)
            {
                _cell[side] += side == 0 ? -1 : 1;
            }

            return limit;
        }
    }
}
