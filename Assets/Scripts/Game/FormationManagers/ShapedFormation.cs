using System.Collections.Generic;
using FormationSystem;
using UnityEngine;

namespace Game
{
    public enum FormationShape
    {
        Trail,
        Echelon,
        ArrowHead,
        BattleSpread
    }

    /// <summary>
    /// A formation whose shape can be changed while it is flying.
    /// The FormationFramework shapes are fixed classes, so the slot layout is borrowed from an instance of the chosen one.
    /// Wingmen read their slot from <see cref="GetMemberPosition"/> every frame, so a new shape or spacing takes effect at once.
    /// </summary>
    public class ShapedFormation<T> : BalancedFormation<T> where T : IFormationMember<T>
    {
        private Formation<T> layout;

        public FormationShape Shape { get; private set; }

        public ShapedFormation(FormationShape shape)
        {
            Shape = shape;
            layout = CreateLayout(shape);
        }

        public static string GetDisplayName(FormationShape shape)
        {
            switch (shape)
            {
                case FormationShape.ArrowHead:
                    return "Arrowhead";
                case FormationShape.BattleSpread:
                    return "Battle Spread";
                default:
                    return shape.ToString();
            }
        }

        public void SetShape(FormationShape shape)
        {
            if (shape == Shape)
            {
                return;
            }

            Shape = shape;
            layout = CreateLayout(shape);

            // Balanced shapes can leave gaps in the slot numbers after losses, which other shapes would show as holes,
            // so the members are renumbered in their current order. The leader keeps slot 0.
            List<T> ordered = new List<T>(members);
            ordered.Sort((a, b) => a.PositionIndex.CompareTo(b.PositionIndex));
            for (int i = 0; i < ordered.Count; i++)
            {
                ordered[i].PositionIndex = i;
                TryResetLeader(ordered[i]);
                ordered[i].Position = GetMemberPosition(i);
            }
        }

        public override Vector3 GetMemberPosition(int memberIndex)
        {
            return layout.GetMemberPosition(memberIndex);
        }

        public override void RemoveMember(T memberToRemove)
        {
            if (layout is BalancedFormation<T>)
            {
                base.RemoveMember(memberToRemove);
                return;
            }

            // Same as Formation.RemoveMember, which BalancedFormation hides: everyone behind moves up one slot.
            int removedMemberIndex = memberToRemove.PositionIndex;
            members.Remove(memberToRemove);
            if (members.Count == 0)
            {
                leader = default;
                return;
            }

            foreach (T member in members)
            {
                if (member.PositionIndex > removedMemberIndex)
                {
                    member.PositionIndex--;
                    TryResetLeader(member);
                    member.Position = GetMemberPosition(member.PositionIndex);
                }
            }
        }

        private static Formation<T> CreateLayout(FormationShape shape)
        {
            switch (shape)
            {
                case FormationShape.Trail:
                    return new Trail<T>();
                case FormationShape.Echelon:
                    return new Echelon<T>();
                case FormationShape.ArrowHead:
                    return new ArrowHead<T>();
                case FormationShape.BattleSpread:
                    return new BattleSpread<T>();
                default:
                    throw new System.ArgumentException("Invalid formation shape");
            }
        }
    }
}
