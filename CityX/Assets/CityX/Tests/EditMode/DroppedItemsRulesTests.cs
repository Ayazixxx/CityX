using CityX.Character;
using CityX.Core;
using CityX.Items;
using NUnit.Framework;
using UnityEngine;

namespace CityX.Tests
{
    /// <summary>
    /// The rules a dropped item's messages are held to (DroppedItemsNetwork), and the inventory's side of dropping and picking up: what the server
    /// lets through, whose id is whose, a drop's state surviving the trip, and whether an item would fit.
    /// </summary>
    public sealed class DroppedItemsRulesTests
    {
        private static ItemDropMessage Sword(long id) => new ItemDropMessage
        {
            Id = id, ItemId = ItemRegistry.SpikeSword, Durability = -1, Position = new Vector3(3.0f, 1.2f, -4.0f), Rotation = Quaternion.identity,
            Velocity = new Vector3(0.5f, 1.5f, 0.0f), Spin = new Vector3(0.0f, 0.0f, 4.0f),
        };

        [Test]
        public void TheServerLetsThroughOnlyAKnownItemWithSaneNumbers()
        {
            long id = (1L << 32) | 1;
            Assert.IsTrue(DroppedItemsNetwork.Acceptable(Sword(id)));

            ItemDropMessage unknown = Sword(id);
            unknown.ItemId = "no_such_item";
            Assert.IsFalse(DroppedItemsNetwork.Acceptable(unknown), "an item nobody knows was let through");

            Assert.IsFalse(DroppedItemsNetwork.Acceptable(Sword(0)), "an id of nobody's was let through");
            Assert.IsFalse(DroppedItemsNetwork.Acceptable(Sword(-5)), "a machine's own local id was let through");

            ItemDropMessage nan = Sword(id);
            nan.Position = new Vector3(float.NaN, 0.0f, 0.0f);
            Assert.IsFalse(DroppedItemsNetwork.Acceptable(nan), "a position that is not a number was let through");

            ItemDropMessage fast = Sword(id);
            fast.Velocity = Vector3.up * 500.0f;
            Assert.IsFalse(DroppedItemsNetwork.Acceptable(fast), "a sword thrown at 500 m/s was let through");
        }

        [Test]
        public void ADropsIdSaysWhichPlayerMadeIt()
        {
            for (int client = 0; client < 5; client++)
            {
                long id = ((long)(client + 1) << 32) | 77u;
                Assert.AreEqual(client, DroppedItemsNetwork.IdOwner(id));
            }
        }

        /// <summary>A client number is handed out again once its player has left, and what they dropped still lies there under the same ids.</summary>
        [Test]
        public void ANewDropNeverGetsTheIdOfOneStillLyingThere()
        {
            var go = new GameObject("DroppedItemsNetwork");
            try
            {
                var network = go.AddComponent<DroppedItemsNetwork>();
                network.Target = new DroppedItems { PrefabFor = _ => null };
                long lying = DroppedItemsNetwork.ToDrop(Sword(network.NewId())).Id;
                var visit = new GameObject("DroppedItemsNetwork, joined again");
                visit.transform.SetParent(go.transform);
                var again = visit.AddComponent<DroppedItemsNetwork>();
                again.Target = network.Target;
                again.Target.Show(new ItemDrop { Id = lying, ItemId = ItemRegistry.SpikeSword });

                long id = again.NewId();

                Assert.AreNotEqual(lying, id, "the new drop got the id of one already lying there: it would vanish");
                Assert.AreEqual(DroppedItemsNetwork.IdOwner(lying), DroppedItemsNetwork.IdOwner(id));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        /// <summary>A brick lies where it was thrown to, which is not at its thrower's hand; a sword is let go of at the body.</summary>
        [Test]
        public void AThrownStoneMayLandFurtherOffThanAWeaponIsDropped()
        {
            Assert.AreEqual(DroppedItemsNetwork.ThrownDropReachMetres, DroppedItemsNetwork.ReachFor(ThrowingStoneKinds.Brick));
            Assert.AreEqual(DroppedItemsNetwork.ThrownDropReachMetres, DroppedItemsNetwork.ReachFor(ThrowingStoneKinds.Rock));
            Assert.AreEqual(DroppedItemsNetwork.DropReachMetres, DroppedItemsNetwork.ReachFor(ItemRegistry.SpikeSword));
        }

        /// <summary>The weapon of somebody who dies falling faster than the server lets a drop go is shared all the same.</summary>
        [Test]
        public void WhatABodyLetsGoOfInAFastFallIsStillLetThrough()
        {
            var body = new GameObject("Falling body");
            try
            {
                ItemDrop drop = DroppedItem.LetGo(ItemRegistry.SpikeSword, ItemInstanceData.None, new Pose(new Vector3(0.4f, 1.6f, 0.3f), Quaternion.identity),
                    body.transform, Vector3.down * 68.0f, Vector3.zero);
                drop.Id = (1L << 32) | 1;
                Assert.IsTrue(DroppedItemsNetwork.Acceptable(DroppedItemsNetwork.ToMessage(drop)));
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        /// <summary>Let go at speed high up it lands far along, and whoever stands by it there may pick it up.</summary>
        [Test]
        public void HowFarAlongAThingMayLandGoesByItsSpeedAndItsFall()
        {
            var released = new Vector3(0.0f, 120.0f, 0.0f);
            var at = new Vector3(90.0f, 0.0f, 0.0f);
            Assert.IsTrue(DroppedItemsNetwork.CouldHaveFallenTo(released, at, new Vector3(20.0f, 0.0f, 0.0f)));
            Assert.IsFalse(DroppedItemsNetwork.CouldHaveFallenTo(released, at), "let go standing still, it was believed to have come down 90 m away");
        }

        [Test]
        public void ADropsStateAndPathSurviveTheTrip()
        {
            var drop = new ItemDrop
            {
                Id = (3L << 32) | 9, ItemId = ItemRegistry.GlassBottle, Data = new ItemInstanceData { HasDurability = true, Durability = 2 },
                Position = new Vector3(1.0f, 2.0f, 3.0f), Rotation = Quaternion.Euler(10.0f, 20.0f, 30.0f), Velocity = Vector3.up, Spin = Vector3.right,
            };
            ItemDrop back = DroppedItemsNetwork.ToDrop(DroppedItemsNetwork.ToMessage(drop));
            Assert.AreEqual(drop.Id, back.Id);
            Assert.AreEqual(drop.ItemId, back.ItemId);
            Assert.IsTrue(back.Data.HasDurability);
            Assert.AreEqual(2, back.Data.Durability, "a bottle's cracks were lost on the way");
            Assert.AreEqual(drop.Position, back.Position);
            Assert.AreEqual(drop.Velocity, back.Velocity);

            ItemDrop plain = DroppedItemsNetwork.ToDrop(DroppedItemsNetwork.ToMessage(new ItemDrop { Id = 1L << 32, ItemId = ItemRegistry.SpikeSword }));
            Assert.IsFalse(plain.Data.HasDurability, "a sword arrived with a durability it never had");
            Assert.IsTrue(plain.Data.IsEmpty, "a sword arrived with a state it never had");
        }

        /// <summary>A gun let go of and picked up again, by anyone on any machine, has the rounds it was dropped with: dropping it is no reload.</summary>
        [Test]
        public void ADroppedGunsRoundsSurviveTheTrip()
        {
            var drop = new ItemDrop
            {
                Id = (2L << 32) | 4, ItemId = ItemRegistry.Pistol, Data = new ItemInstanceData { HasAmmo = true, Magazine = 3, Reserve = 0 },
                Position = new Vector3(1.0f, 2.0f, 3.0f), Rotation = Quaternion.identity,
            };
            ItemDropMessage message = DroppedItemsNetwork.ToMessage(drop);
            Assert.IsTrue(DroppedItemsNetwork.Acceptable(message));
            ItemDrop back = DroppedItemsNetwork.ToDrop(message);
            Assert.IsTrue(back.Data.HasAmmo, "a gun arrived without its rounds: picked up, it would be full");
            Assert.AreEqual(3, back.Data.Magazine);
            Assert.AreEqual(0, back.Data.Reserve);
            Assert.IsFalse(back.Data.HasDurability, "a gun arrived with a durability it never had");

            message.Reserve = -40;
            Assert.IsFalse(DroppedItemsNetwork.Acceptable(message), "a gun with fewer than no rounds was let through");
            message.Reserve = DroppedItemsNetwork.MaxRounds + 1;
            Assert.IsFalse(DroppedItemsNetwork.Acceptable(message), "a gun with more rounds than any carries was let through");
        }

        [Test]
        public void ADroppedCansGasolineSurvivesTheTrip()
        {
            var drop = new ItemDrop
            {
                Id = (2L << 32) | 5, ItemId = ItemRegistry.JerryCan, Data = new ItemInstanceData { HasContents = true, Contents = 3.5f },
                Position = new Vector3(1.0f, 2.0f, 3.0f), Rotation = Quaternion.identity,
            };
            ItemDropMessage message = DroppedItemsNetwork.ToMessage(drop);
            Assert.IsTrue(DroppedItemsNetwork.Acceptable(message));
            ItemDrop back = DroppedItemsNetwork.ToDrop(message);
            Assert.IsTrue(back.Data.HasContents, "a can arrived without what was in it: picked up, it would be full");
            Assert.AreEqual(3.5f, back.Data.Contents, 1e-6f);
            Assert.IsFalse(back.Data.HasAmmo);

            message.Contents = float.NaN;
            Assert.IsFalse(DroppedItemsNetwork.Acceptable(message), "a can holding not-a-number was let through");
            message.Contents = -1.0f;
            Assert.IsFalse(DroppedItemsNetwork.Acceptable(message), "a can holding less than nothing was let through");
        }

        /// <summary>
        /// What lies on this machine alone (the weapons in Old Guy's house) no server saw given: the next save says so, or a friend's server takes it
        /// out of the bag again (docs/SERVER_SAVING.md, step 3b).
        /// </summary>
        [Test]
        public void AThingOfThisMachinesOwnIsMarkedForTheServerAsItIsTaken()
        {
            var go = new GameObject("Inventory");
            try
            {
                PlaySession.Clear();
                var inventory = go.AddComponent<Inventory>();
                var lying = new DroppedItems { PrefabFor = _ => null };
                lying.Drop(new ItemDrop { ItemId = ItemRegistry.KitchenKnife }, shared: false);

                Assert.IsTrue(lying.Take(lying.Current()[0].Id, inventory));

                Assert.IsTrue(inventory.HasItem(ItemRegistry.KitchenKnife));
                Assert.IsTrue(PlaySession.AdminEdited);
            }
            finally
            {
                PlaySession.Clear();
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void AnItemFitsWhenThereIsAStackWithRoomOrAnEmptySlot()
        {
            var go = new GameObject("Inventory");
            try
            {
                var inventory = go.AddComponent<Inventory>();
                Assert.IsTrue(inventory.HasRoomFor(ItemRegistry.SpikeSword));
                for (int i = 0; i < Inventory.StorageSlotCount; i++)
                {
                    Assert.IsTrue(inventory.AddItem(ItemRegistry.CombatSword, 1));
                }
                Assert.IsFalse(inventory.HasRoomFor(ItemRegistry.SpikeSword), "a full inventory said a sword would fit");
                Assert.IsFalse(inventory.HasRoomFor("no_such_item"));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
