# Hobos: talking, trading, outfits (owner, 2026-11-27)

Owner's request, word for word where it sets the rules:

"add interacting with npcs and trading starting with just the hobos. make the trading menu just like the steam trade menu but with our ingame
items. just make a basic trade menu for now and make it so they always accept trades for now. also make it so for all the clothes that the
different hobos have equipped right now, make their outfits randomized with the skins i drew staying the same under but make the outfits
randomized from a selection of all the different clothing items the various hobos have equipped now, but make it so only the bald guy can have
the hood on version of the browncoat or blackcoat (for now because I havent fixed hair clipping yet)."

"when you press E on the hobos, they have a bunch of dialogue options that play at random ... those are their "greeting" when you press e on
them and then you can respond with lets trade or tell me about yourself. in which they respond with a random one of these options and that hobo
sticks with their answer so its not a random answer you get everytime if you asked the same hobo. the answer they give is dependent on the hobo
and they all have a random chance of having any of these answers"

## Greetings (one at random each time E is pressed)

- Sup
- Yo
- What do you want
- Sup man
- Hey friend
- What in God’s name do you want
- Im kind of busy right now…
- What is it that you want
- What’s going on
- Greetings
- Dude I’m busy right now
- Howdy
- Wassup
- What’s up
- Hey friend
- Hi friend
- Sup dude
- What u want
- You got any space meth?
- Yo you got any space meth?
- Ay man you got any space meth?
- My dawg I know you got some space meth on you lemme get some.

## Replies the player can give

- Let's trade
- Tell me about yourself

## "Tell me about yourself" (one per hobo, picked once and kept)

- Idk I forgot long ago.
- Im like a traveler who fights demons and monsters. Haha no Im just a bum loser. Im gonna kill myself.
- I used to be an adventurer like you but then I got aids.
- I was an orphan from birth and very bad things happened to me and now I’m here.
- I was shot in the face with a machine gun 5 times and didn’t die.
- I watched my entire family get murdered right in front of me and I didn’t even cry
- I once fought 50 giants and skinned their skin and made a tent that I lived in for years.
- Why do you even care. you fucking idiot loser. IM GONNA KILL YOU!!!!
- Im addicted to space meth.
- Im 23 years old and im on drugs and im gay and retarded.
- Im like a sketchy guy, you don’t want to mess with me.
- Oh I got really into sniffing paint as well as space meth from the people I was hanging around and I just haven’t been able to get back on my feet since, plus its like the end of the world so i’m really not that motivated to get my life together at the moment. I’m just hanging out on the block all day doing space meth all day it’s great.
- I was raised in the streets dawg. I’m a real thug street gangster bro you don’t want me mess with me at all one bit.
- Don’t worry about it.
- That’s none of your business okay. I don’t even know who you are.
- I been living here on the streets for over 45 years. I done seen more murders, rapes, killings and dead bodies than you can imagine.
- I can’t remember anything since the storm.
- I was a sewer dweller for 27 years and I just decided one day do come to the surface and live with these hobos and do space meth.
- Don’t even worry about it man.
- That is none of your concern.

## How it plays

- **E on a hobo** (alive, in reach, looked at: `NpcTalker` on the player, `NpcTalk` on him) opens a box low on the screen: "Hobo", one of the
  greetings at random, and the answers **1 Let's trade**, **2 Tell me about yourself**, **Bye [Esc]** (keys or clicks). While it is open the
  controls are the window's (`WindowHold`, shared with the loot window); Escape, E (the key that opened it; a controller's B) or walking away closes it (2026-11-28, owner: every menu closes with Escape and the key that opened it; Tab and Space did before). On the trade page Escape and E go back to the talk.
- **He stops and faces you** (owner, 2026-11-28: "make it so hobos stop and face you"): while talked to (`NpcTalk.Listener`) his wandering
  gives way (`SwordsmanBrain.Act`): a body turns only as it moves, so he shuffles round as a stroll comes round from a wall
  (`NpcWander.ShuffleShare`) until he faces the talker within 8 degrees (`FacesListenerDegrees`), then stands. The talk closed, he wanders on.
  A second player talking to him takes him over; the first closing does not end the second's.
- **Tell me about yourself**: his story. Each hobo has one, picked from his persona (`NpcPersona`, `HoboLines.StoryOf`), so asking again, or
  another player asking, gets the same answer.
- **Let's trade** opens the trade window (`TradeWindowView`), Steam's layout and colours: the inventory on the left with a tab for yours and his,
  "Your offer" and "Hobo's offer" on the right, Make offer. A click puts an item in the offer on its side, a click on an offered item takes
  it back. He has what he carries (`CarriedLoot`: his empty bottles). He always accepts for now. What he is given he carries: he throws a
  traded bottle like his own, and it is found on his body if he falls. Only the bag is traded (not what is worn or in hand); stacks go one by one.
- **Outfits** (`RandomOutfit`): every hobo is dressed at random a slot at a time (gloves, shirt, coat, trousers, shoes) from what the owner's four
  hobo characters wear: black fingerless gloves; the black or white T-shirt, or none (as hobo4); the green parka, the Brown Coat or the black coat;
  black jeans, khakis or grey jeans; the black-and-white or black sneakers. His painted skin, hair and beard stay his look's. The hood goes up
  only on brack guy, the bald one, in the Brown or black coat, half the time (`HoboBuilder.IsBald`).

## Every screen the same

- **One number a hobo** (`NpcPersona`): made from his network object's id, which every machine is given with him (late arrivals too), so
  nothing is sent for it; offline it is rolled. His outfit, his hood and his story are picked from it.
- **Who talks to him**: the talker's machine tells the server (`NetworkedCorpseLoot.TellTalking`: only for a body the sender drives, within 12 m),
  which tells every machine; his owner's turns him, and every copy is moved as the owner's body moves, so all see him face the talker. A
  talker who leaves without a word (gone, or more than 12 m off) is no longer listened to.
- **Greetings** are at random on each tap, on each player's own screen (the owner's "play at random").
- **A trade** goes through the server (`NetworkedCorpseLoot.Trade`): it checks he still has what was asked for, the items are real, at most 20 a
  side, and the trader stands within 12 m; then tells every machine what he carries now (his owner's too, and the buffered list late arrivals get)
  and tells the trader it went through, so their bag takes what they asked for. Two players asking for his last bottle at once: the first gets it,
  the second's trade falls through and their items come back.

## Tests

`HoboTalkTests` (the lines; a story his alone and kept; greetings at random; outfits one a slot and varied; the hood only on the bald look and only
in the brown or black coat; a trade put together and taken apart; every hobo prefab and networked copy dressed at random, talking, trading through
the server), `HoboTalkPlayTests` (greets, the same story to two players, a trade offline, the given brick on his body; talked to he stops and faces the
player, then wanders on), `HoboPlayTests`
(`OnlyTheBaldHoboWearsAHoodUp`, his rolled shirt, coat and trousers are loot), `NetworkedPlayerStateSyncPlayTests.AHoboWearsTheSameOutfitAndTells
TheSameStoryOnEveryScreenAndATradeWithHimReachesThemAll` (also: B talking to him is heard on A's machine, which runs him). Pictures: `HoboTalkCapture` (`hobotalk-*.png`).

## Not done

- Only hobos talk; no prices or refusals yet ("always accept for now").
- No item icons in the trade window (names in their rarity's colour, as the inventory shows them).
