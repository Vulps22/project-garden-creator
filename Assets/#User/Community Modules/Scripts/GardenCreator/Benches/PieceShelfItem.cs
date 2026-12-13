using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>A piece, or the buy point socket, on the shelf: gives a new one at the model's scale while the table has a core.</summary>
    public class PieceShelfItem : ShelfItem
    {
        private short _index;

        public void Init(Bench bench, XRGrabInteractable grab, short index)
        {
            Init(bench, grab);
            _index = index;
        }

        public override void Place() => _bench.PlacePiece(_index);

        protected override IXRSelectInteractable Dispense(Vector3 position, Quaternion rotation) => _bench.CreatePiece(_index, position, rotation)?.Grab;
    }
}
