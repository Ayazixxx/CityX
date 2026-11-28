using FishNet.Object;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>
    /// A body named across the machines of a session, for code that does not know the network types: its id (the same on every machine) and, from
    /// an id heard from another machine, this machine's own copy of that body (looked up in the session the hearing body belongs to: a test's scene
    /// holds every machine's copies at once). Offline there are no ids (-1) and nothing to find.
    /// </summary>
    public static class SessionBodies
    {
        public static int IdOf(GameObject body)
        {
            NetworkObject nob = body != null ? body.GetComponent<NetworkObject>() : null;
            return nob != null && nob.IsSpawned ? nob.ObjectId : -1;
        }

        /// <summary>The body with session id <paramref name="id"/> as the machine <paramref name="hearer"/> is on holds it, or null.</summary>
        public static GameObject Find(int id, GameObject hearer)
        {
            NetworkObject on = hearer != null ? hearer.GetComponent<NetworkObject>() : null;
            if (id < 0 || on == null || !on.IsSpawned || on.NetworkManager == null)
            {
                return null;
            }
            if (on.NetworkManager.IsClientStarted && on.NetworkManager.ClientManager.Objects.Spawned.TryGetValue(id, out NetworkObject found) && found != null)
            {
                return found.gameObject;
            }
            return on.NetworkManager.IsServerStarted && on.NetworkManager.ServerManager.Objects.Spawned.TryGetValue(id, out found) && found != null
                ? found.gameObject : null;
        }
    }
}
