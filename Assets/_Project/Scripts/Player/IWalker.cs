using UnityEngine;

namespace Prehistoric
{
    // What the paws need to know about whoever they belong to.
    public interface IWalker { Camera Cam { get; } Vector3 Eye { get; } Vector3 Up { get; } Vector3 Fwd { get; } Vector3 Feet { get; } bool Grounded { get; } bool Running { get; } float Speed { get; } float Stride { get; } /* 0 when not digging, else the swing of the claws */ float Claw { get; } }
}
