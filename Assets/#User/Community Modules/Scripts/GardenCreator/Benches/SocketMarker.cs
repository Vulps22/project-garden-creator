using TMPro;
using UnityEngine;

namespace Vulps22.Test.GardenCreator.Benches
{
    /// <summary>What marks a buy point socket: its number above it and an arrow out of its front (+Z), the side Grow a Garden's buy point sign faces.</summary>
    public class SocketMarker : MonoBehaviour
    {
        [SerializeField] private TMP_Text[] _numbers;

        /// <summary>Puts the marker on a socket, one marker unit being worldSize metres whatever the socket's scale.</summary>
        public void Attach(Transform socket, float worldSize)
        {
            transform.SetParent(socket, false);
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            transform.localScale = Vector3.one * (worldSize / socket.lossyScale.x);
        }

        public void SetNumber(int number)
        {
            foreach (TMP_Text text in _numbers) text.text = number.ToString();
        }
    }
}
