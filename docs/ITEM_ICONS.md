# Item icons

Owner, 2026-11-28: "can you generate an icon for each item that goes in inventory like how you did with the hairstyles."

Every item has a picture in the bag (`InventoryPanelView`: each storage and equip slot shows it, the name in small type under it). The pictures
are baked, not drawn at runtime: `UI/Resources/ItemIcons/{item id}.png`, loaded by `ItemIcons.For(itemId)`.

## The look

As the creator's hair icons (`HairIconBaker`; owner, 2026-11-05: "make the icons pixelated"): the item's own model in the game's cel look,
black lines one picture pixel wide, drawn 32 pixels across and shown as hard blocks in a 128-pixel picture (`PixelShot`: rendered at eight
times the size with MSAA and halved three times, so edges are smooth before they are made blocks). See-through round the item: it is
photographed on a black and on a white backdrop, and how much of the backdrop shows through a pixel says how much of it is the item
(`ItemIconFraming.CutOut`); a pixel is solid or see-through, nothing between. Imported unsmoothed (`ItemIconImport`, sharing
`PixelIconImport` with the hair icons).

Lights turn with the camera: a key from above and left of it, a cool fill from the right, a warm light from behind the item.

## How each item is posed

- **Held things** (weapons, tools, ammo, drinks, shields, back gear): a copy of the meshes the prefab shows, with none of its scripts, laid
  along the diagonal: its longest side up and to the right, its next longest across (up and to the left), its thinnest toward the camera, so a
  sword shows the flat of its blade and a pistol its side, grip down (`ItemIconFraming.AlongTheDiagonal`).
- **Clothes** (anything wearable): put on the game's own body by its own inventory (`Inventory.EquipItemId`, so every kind of garment, mask,
  glove or shoe goes on as it does in play), then everything the body showed before is hidden: what is left is the garment in its worn shape.
  Seen from the front and a little above, except (`ItemIconFraming.WornFrom`): a pair with nothing on the body's middle (shoes, gloves) by
  its right one from that side (both, far apart, were specks); a thing hanging behind the body (a cape) from behind.
- The camera stands just far enough off that every vertex is in the square with 8% room round it, through a long lens (20 degrees) so the
  near end of a thing at an angle does not swell (`ItemIconFraming.Stand`).

## Baking

A play-mode bake (garments need the game running to go on), Explicit, needs a graphics device:

    powershell -ExecutionPolicy Bypass -File tools/unity_tests.ps1 -Platform PlayMode -Graphics -Filter CityX.Tests.ItemIconBake

It reads the item list from `NetworkedPlayer.prefab`'s inventory (every item with a model), writes every picture, removes those of items
there are no longer, and writes a sheet of them all to `Logs/CityShots/item-icons.png` (names row by row in `item-icons.txt`). A new item,
or a changed model, needs a re-bake; an item with no picture shows its name alone.

## Open

- The long thin weapons (the staffs, the swords, the bat) are one or two pixels wide at 32 across: the staffs all look alike. Asked the owner
  (2026-11-28) whether to keep 32 like the hair or go finer for items.
