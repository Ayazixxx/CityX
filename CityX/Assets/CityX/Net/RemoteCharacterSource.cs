using System;
using System.Collections.Generic;
using CityX.Core;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;

namespace CityX.Net
{
    /// <summary>
    /// The characters of a server joined across the network: each question goes to its <see cref="CharacterServer"/> with this copy's
    /// <see cref="PlayerKey"/>, and the answer comes back later. Put in <see cref="CharacterSources.Current"/> by the title when a join
    /// succeeds.
    /// </summary>
    public sealed class RemoteCharacterSource : ICharacterSource, IDisposable
    {
        private readonly NetworkManager _manager;
        private readonly Dictionary<int, Action<CharacterReply>> _waiting = new Dictionary<int, Action<CharacterReply>>();
        private readonly Dictionary<int, List<CharacterSave>> _lists = new Dictionary<int, List<CharacterSave>>();
        private int _nextTicket = 1;
        private bool _serverHasGone;

        public RemoteCharacterSource(NetworkManager manager)
        {
            _manager = manager;
            _manager.ClientManager.RegisterBroadcast<CharacterReply>(OnReply);
            _manager.ClientManager.OnClientConnectionState += OnConnectionState;
        }

        public void Dispose()
        {
            if (_manager != null)
            {
                _manager.ClientManager.UnregisterBroadcast<CharacterReply>(OnReply);
                _manager.ClientManager.OnClientConnectionState -= OnConnectionState;
            }
        }

        /// <summary>The server has gone: it answers nothing any more, so whatever waits for it is told no, as is all that is asked from now on.</summary>
        private void OnConnectionState(ClientConnectionStateArgs args)
        {
            if (args.ConnectionState != LocalConnectionState.Stopped)
            {
                return;
            }
            _serverHasGone = true;
            var waiting = new List<KeyValuePair<int, Action<CharacterReply>>>(_waiting);
            _waiting.Clear();
            foreach (KeyValuePair<int, Action<CharacterReply>> question in waiting)
            {
                question.Value(new CharacterReply { Ticket = question.Key });
            }
        }

        public void List(Action<List<CharacterSave>> done)
        {
            _lists[_nextTicket] = new List<CharacterSave>();   // the ticket Ask is about to use: ready before any answer can arrive
            Ask(CharacterRequest.List, null, reply => done(TakeList(reply.Ticket)));
        }

        public void Create(CharacterSave requested, Action<CharacterSave> done) =>
            Ask(CharacterRequest.Create, JsonUtility.ToJson(requested), reply => done(reply.Ok ? CharacterServer.Parse(reply.Payload) : null));

        public void Delete(string characterId, Action<bool> done) =>
            Ask(CharacterRequest.Delete, characterId, reply => done(reply.Ok));

        public void Play(string characterId, Action<CharacterSave, bool> done) =>
            Ask(CharacterRequest.Play, characterId, reply => done(reply.Ok ? CharacterServer.Parse(reply.Payload) : null, reply.IsAdmin));

        public void Save(CharacterSave character, bool adminEdited)
        {
            SavesOnTheWay++;
            Ask(CharacterRequest.Save, JsonUtility.ToJson(character), reply => SavesOnTheWay--, adminEdited);
        }

        /// <summary>Saves sent that the server has not said it has, and may yet.</summary>
        public int SavesOnTheWay { get; private set; }

        private void Ask(string kind, string payload, Action<CharacterReply> answered, bool adminEdited = false)
        {
            int ticket = _nextTicket++;
            if (_serverHasGone)
            {
                answered(new CharacterReply { Ticket = ticket });
                return;
            }
            _waiting[ticket] = answered;
            _manager.ClientManager.Broadcast(new CharacterRequest { Ticket = ticket, Kind = kind, PlayerKey = PlayerKey.Local, Payload = payload, AdminEdited = adminEdited });
        }

        private void OnReply(CharacterReply reply, Channel channel)
        {
            if (reply.Kind == CharacterReply.Item)
            {
                CharacterSave character = CharacterServer.Parse(reply.Payload);
                if (character != null && _lists.TryGetValue(reply.Ticket, out List<CharacterSave> list))
                {
                    list.Add(character);
                }
                return;
            }
            if (_waiting.TryGetValue(reply.Ticket, out Action<CharacterReply> answered))
            {
                _waiting.Remove(reply.Ticket);
                answered(reply);
            }
        }

        private List<CharacterSave> TakeList(int ticket)
        {
            List<CharacterSave> list = _lists.TryGetValue(ticket, out List<CharacterSave> found) ? found : new List<CharacterSave>();
            _lists.Remove(ticket);
            return list;
        }
    }
}
