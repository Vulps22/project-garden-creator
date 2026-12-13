using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Vulps22.Test.GardenCreator.Islands
{
    /// <summary>A shelf category: its name and its pieces by wire index.</summary>
    public struct PieceGroup
    {
        public string Name;
        public short[] Pieces;
    }

    /// <summary>
    /// Every island piece by wire index, the buy point socket's model, and the shelf's categories. A piece's id is its
    /// prefab's name. Authored as plain arrays only: arrays of custom serializable types arrive empty in Somnium.
    /// </summary>
    public class PieceCatalog : MonoBehaviour
    {
        /// <summary>The wire index that means a buy point socket rather than a piece.</summary>
        public const short SocketIndex = -1;

        [SerializeField] private GameObject[] _pieces;
        [SerializeField] private GameObject _socket;
        [SerializeField] private string[] _categoryNames;
        [Tooltip("Each piece's category, by its place in Category Names; one entry per piece.")]
        [SerializeField] private int[] _pieceCategories;
        [Tooltip("The category that holds the buy point socket.")]
        [FormerlySerializedAs("_socketCategory")]
        [SerializeField] private int _socketCategory;

        private PieceGroup[] _groups;
        private Dictionary<string, short> _byId;

        public int Count => _pieces.Length;

        public int GroupCount => Groups.Length;

        /// <summary>The prefab for a wire index: a piece, or the socket's model for SocketIndex.</summary>
        public GameObject Prefab(short index) => index == SocketIndex ? _socket : _pieces[index];

        public PieceGroup Group(int index) => Groups[index];

        /// <summary>The wire index of a piece by its id (its prefab's name); false for an id this world does not ship.</summary>
        public bool TryIndexOf(string id, out short index)
        {
            if (_byId == null)
            {
                _byId = new Dictionary<string, short>();
                for (short i = 0; i < _pieces.Length; i++) _byId[_pieces[i].name] = i;
            }
            return _byId.TryGetValue(id, out index);
        }

        private PieceGroup[] Groups => _groups ??= BuildGroups();

        private PieceGroup[] BuildGroups()
        {
            List<short>[] members = new List<short>[_categoryNames.Length];
            for (int c = 0; c < members.Length; c++) members[c] = new List<short>();
            members[_socketCategory].Add(SocketIndex);
            for (short i = 0; i < _pieces.Length; i++) members[_pieceCategories[i]].Add(i);

            PieceGroup[] groups = new PieceGroup[_categoryNames.Length];
            for (int c = 0; c < groups.Length; c++) groups[c] = new PieceGroup { Name = _categoryNames[c], Pieces = members[c].ToArray() };
            return groups;
        }
    }
}
