using System;
using System.Collections.Generic;
using CityX.Core;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing.Client;
using FishNet.Managing.Server;
using FishNet.Object;
using FishNet.Transporting;
using UnityEngine;

namespace CityX.Character
{
    /// <summary>A player's report, to the server (docs/REPORTS.md).</summary>
    public struct ReportMessage : IBroadcast
    {
        public int Kind;
        public int Reason;

        /// <summary>The body of the player reported, or wearing the shirt (its object id); -1 for graffiti.</summary>
        public int Body;

        /// <summary>A shirt's design id, or a graffiti piece's number.</summary>
        public string Picture;

        public string Explanation;

        /// <summary>The reporter's screen as they opened REPORT, a small JPEG; may be empty.</summary>
        public byte[] Screenshot;
    }

    /// <summary>The server's answer to a report (<see cref="ReportOutcome"/>).</summary>
    public struct ReportAnswer : IBroadcast
    {
        public int Outcome;
    }

    public enum ReportOutcome
    {
        Kept = 0,
        TooSoon = 1,
        NotFound = 2,
        NoAnswer = 3,
    }

    /// <summary>
    /// REPORTS TO THE SERVER (docs/REPORTS.md; owner, 2026-12-17: a report for cheating and for pictures, nothing else). A client sends what
    /// the player picked; the server names everyone itself (the character each connection plays: a report cannot claim to be from or about
    /// anybody else), takes the reported picture from its own store (a shirt's design, a graffiti piece), learns who put it up from what it
    /// saw (<see cref="PutUp"/>), and keeps it all as a folder (Core.ReportBook) beside its saves. One answer back: kept, too soon (the same
    /// thing once in ten minutes), or not found. FishNet broadcasts on the city streamer, as the designs' are.
    /// </summary>
    public sealed class ReportNetwork : SessionRelay
    {
        /// <summary>Who put each picture up, as this server saw it: a design's first uploader, a graffiti piece's last painter.</summary>
        private static readonly Dictionary<string, string> PutUpBy = new Dictionary<string, string>();

        [Tooltip("Where the reports are kept; empty: beside the server's saves. Tests point it elsewhere.")]
        public string Folder;

        private ReportBook _book;
        private Action<ReportOutcome> _answered;

        public static ReportNetwork Active { get; private set; }

        /// <summary>Whether this machine is in a session it could report to.</summary>
        public bool CanReport => CanSend;

        private void OnEnable()
        {
            Active = this;
        }

        private void OnDisable()
        {
            if (Active == this)
            {
                Active = null;
            }
            Answer(ReportOutcome.NoAnswer);
        }

        public static string ShirtKey(string designId) => "shirt " + designId;

        public static string GraffitiKey(int pieceId) => "graffiti " + pieceId;

        /// <summary>The server saw <paramref name="sender"/> put up the picture <paramref name="key"/> (<see cref="ShirtKey"/>, <see cref="GraffitiKey"/>).</summary>
        public static void PutUp(string key, NetworkConnection sender, bool onlyTheFirst)
        {
            if (sender != null && !(onlyTheFirst && PutUpBy.ContainsKey(key)))
            {
                PutUpBy[key] = Who(sender, sender.FirstObject);
            }
        }

        public void Send(ReportMessage report, Action<ReportOutcome> answered)
        {
            Answer(ReportOutcome.NoAnswer);   // (one at a time: a report still unanswered is given up)
            if (!CanSend)
            {
                answered?.Invoke(ReportOutcome.NoAnswer);
                return;
            }
            _answered = answered;
            Session.ClientManager.Broadcast(report);
        }

        protected override void HearAsServer(ServerManager server, bool on)
        {
            Hear<ReportMessage>(server, on, OnReportAtServer);
            _book = on ? new ReportBook(string.IsNullOrEmpty(Folder) ? ReportBook.LocalRoot : Folder) : null;
            if (!on)
            {
                PutUpBy.Clear();
            }
        }

        protected override void HearAsClient(ClientManager client, bool on)
        {
            Hear<ReportAnswer>(client, on, OnAnswerAtClient);
            if (!on)
            {
                Answer(ReportOutcome.NoAnswer);
            }
        }

        private void OnAnswerAtClient(ReportAnswer answer, Channel channel)
        {
            Answer((ReportOutcome)answer.Outcome);
        }

        private void Answer(ReportOutcome outcome)
        {
            Action<ReportOutcome> answered = _answered;
            _answered = null;
            answered?.Invoke(outcome);
        }

        private void OnReportAtServer(NetworkConnection sender, ReportMessage message, Channel channel)
        {
            var kind = (ReportKind)message.Kind;
            if (_book == null || !Answers(sender) || !ReportReasons.IsValid(kind, message.Reason))
            {
                return;
            }
            var report = new Report
            {
                Kind = kind,
                Reason = message.Reason,
                Explanation = ReportBook.Clean(message.Explanation),
                At = DateTime.Now,
                By = Who(sender, sender.FirstObject),
                ByWhere = Where(sender.FirstObject),
            };
            Session.ServerManager.Objects.Spawned.TryGetValue(message.Body, out NetworkObject body);
            if (body != null && body.GetComponent<NetworkedPlayerIdentity>() != null && body.Owner != sender)
            {
                report.About = Who(body.Owner, body);
                report.AboutWhere = Where(body);
            }
            var pictures = new List<KeyValuePair<string, byte[]>>();
            string about = kind == ReportKind.Cheating ? report.About : PictureOf(kind, message.Picture, pictures);
            if (string.IsNullOrEmpty(about))
            {
                Tell(sender, ReportOutcome.NotFound);
                return;
            }
            if (kind != ReportKind.Cheating)
            {
                report.PictureId = about;
                PutUpBy.TryGetValue(about, out report.MadeBy);
                report.MadeBy = report.MadeBy ?? string.Empty;
            }
            if (!_book.Allow(LocalServer.PlayedBy(sender.ClientId) ?? report.By, about, Time.unscaledTimeAsDouble))
            {
                Tell(sender, ReportOutcome.TooSoon);
                return;
            }
            string folder = _book.Keep(report, message.Screenshot, pictures);
            Debug.Log($"CityX server: a report is kept in {folder}");
            Tell(sender, ReportOutcome.Kept);
        }

        /// <summary>The reported picture's key, with the picture itself as PNGs; null when this server does not have it.</summary>
        private static string PictureOf(ReportKind kind, string picture, List<KeyValuePair<string, byte[]>> pictures)
        {
            if (kind == ReportKind.Shirt)
            {
                if (!DesignStore.Local.TryLoad(picture, out byte[] blob) || !ShirtDesignBlob.TryUnpack(blob, out byte[] front, out byte[] back))
                {
                    return null;
                }
                pictures.Add(new KeyValuePair<string, byte[]>("shirt front", front));
                pictures.Add(new KeyValuePair<string, byte[]>("shirt back", back));
                return ShirtKey(picture);
            }
            GraffitiPanel panel = int.TryParse(picture, out int id) ? GraffitiWall.Find(id) : null;
            var canvas = new GraffitiCanvas();
            if (panel == null || !canvas.Decode(panel.Piece.Paint))
            {
                return null;
            }
            var texture = new Texture2D(GraffitiCanvas.Size, GraffitiCanvas.Size, TextureFormat.RGBA32, false);
            texture.SetPixels32(canvas.Pixels);
            pictures.Add(new KeyValuePair<string, byte[]>("graffiti", texture.EncodeToPNG()));
            Destroy(texture);
            return GraffitiKey(id);
        }

        private void Tell(NetworkConnection sender, ReportOutcome outcome)
        {
            Session.ServerManager.Broadcast(sender, new ReportAnswer { Outcome = (int)outcome });
        }

        /// <summary>A player as a report names them: their character as this server knows it, else what their body is called.</summary>
        private static string Who(NetworkConnection connection, NetworkObject body)
        {
            CharacterSave character = connection != null ? LocalServer.CharacterOf(connection.ClientId) : null;
            if (character != null)
            {
                return $"{character.Name} (character {character.Id})";
            }
            string name = body != null ? BodyNames.Of(body) : string.Empty;
            return $"{(string.IsNullOrEmpty(name) ? "somebody" : name)} (connection {(connection != null ? connection.ClientId : -1)})";
        }

        private static string Where(NetworkObject body)
        {
            if (body == null)
            {
                return string.Empty;
            }
            Vector3 at = body.transform.position;
            return $"{at.x:0}, {at.y:0}, {at.z:0}";
        }
    }
}
