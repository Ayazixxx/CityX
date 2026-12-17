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
- I was a sewer dweller for 27 years and I just decided one day to come to the surface and live with these hobos and do space meth.
- Don’t even worry about it man.
- That is none of your concern.

## How it plays

- **E on a hobo** (alive, in reach, looked at: `NpcTalker` on the player, `NpcTalk` on him) opens the conversation every NPC shares
  (`DialogueFrame`, see "The conversation screen" below): him at the left, "Hobo" and one of the greetings at random, and the answers **Let's
  trade**, **Tell me about yourself**, **Bye** at the right, the orange one moved with the up and down arrows (a controller's D-pad) and taken
  with Enter (A). **The talk takes nothing from the player** (owner, 2026-12-01: "you shouldnt be movement locked that would be bad for pvp"):
  they walk, dash and fight through it, the mouse stays on the camera. Escape, E (the key that opened it) or walking away (8 m) ends it
  (2026-11-28, owner: every menu closes with Escape and the key that opened it). The keys 1 and 2 no longer answer: they are the hotbar's
  again now the body moves. The **trade** page does hold the controls (`WindowHold`, shared with the loot window): it is clicked through; there
  Escape and E go back to the talk.
- **He stops and faces you** (owner, 2026-11-28: "make it so hobos stop and face you"): while talked to (`NpcTalk.Listener`) his wandering
  gives way (`SwordsmanBrain.Act`): a body turns only as it moves, so he shuffles round as a stroll comes round from a wall
  (`NpcWander.ShuffleShare`) until he faces the talker within 8 degrees (`FacesListenerDegrees`), then stands. The talk closed, he wanders on.
  A second player talking to him takes him over; the first closing does not end the second's.
- **His name** (owner, 2026-12-01, with two lists, black names and white names, F first and L last; Jesse, Chris, Martin, Tyreek, Dre, Dre'Quan, Demarcus, Shawn, Shantrell, Travis, Antwaine, Ben, Marley, Olajide, Denzel, Amari, Lamar, Jordan, Wade, Mark, Leland, Desmond, Trayvon, Ray, Dayvon, Zayler, Maxim, Taris, Vex, Platner, Brick, Brock, Barack, Usain, Mike, Zachariah, Meyer, Brent, Jerome, Kelz, Kyshawn, Patrice, Dice, Trent, Chet, Crack, Meth, Lean, Izaya, Bane, Cal, Pierce, Shane, Darwin, Ralph, Ralfy, Miles, Lando, Tariq, Slade and Ceej added to the black first names, Kapri, Chambers, Anthony, Maxim, Platner, Mills, Stevens, Wellens, Smith, Coleman, Cash, Freeman, Franklin, Washington, Dawson, Calrissian (never with Lando: `HoboNames.NeverTogether`) and Jones to its last, Steel taken off; Sean, Travis, Owen, Bill, Kyle, Paul, Ben, Richard, Duncan, James, Nathan, Rick, Wade, Ron, Myles, Ray, Shane, Martin, Tony, Toby, Mark, Edd, Tyler, Zayler, Maxim, Taris, Vex, Platner, Brick, Brock, Zachariah, Hunter, Sawyer, Sullivan, Meyer, Silver, Brent, Brandt, Melvin, Dice, Trent, Chet, Crack, Meth, Baylen, Bane, Cal, Zane, Nicholas, Nick, Darwin, Ralph, Ralfy, Miles, Logan, Jake, Chad, Brennan and Slade to the white first names, Owens, Peters, Gacy, Ray, Anthony, Maxim, Platner, Gray, Turner, Allen, Ryland, Mercer, Silver, Silverman, Anson, Mills, Rissman, Reznor, Stevens, Wellens, Rogan, Steckler, Dawson, Dickson and Jones to its last; a third list, Asian names, for "asian1", "Asian2" and "asian3": "make their names randomized from this list. same F L code"
  names): a first and a last name of his look's list (`HoboNames`; "Hobo" white, "hobo2", "brack guy", "hobo4" and "hobo7" black, "Brows" white, "hobo8" and "hobo9" white, the three Asian looks Asian; Chang, Cheng, Matsuda, Hoang, Takemura, Yang, Kitazawa, Jang, Shing, Kurosaki, Hanazaki, Tanaka, Lang, Higa, Nijiya, Jiang and Liang added to its last names, Yong-Li, Yuuji, Ken, Tatsuya, Wo, Wei, Liang, Chen, Zakuto, Zaku, Ren, Zenji, Kuru, Zuru, Zaru, Izaya, Toyoda, Mizuki, Shao, Sheng, Wang, Kaku, Wu-Sheng, Ching-Lao and Kiro to its first and Kazuma and Kazuto to both on 2026-12-02), picked by his
  persona, never the same name twice. Over his head he is "Hobo" until this player has talked to him; then his name is there and at the top
  of the talk (`NpcTalk.Introduced`, per player).
- **Tell me about yourself**: his story. Each hobo has one, picked from his persona (`NpcPersona`, `HoboLines.StoryOf`), so asking again, or
  another player asking, gets the same answer.
- **His threat** (owner, 2026-12-01: "when a hobo says the line 'Why do you even care. you fucking idiot loser. IM GONNA KILL YOU!!!!' he
  after that when you press next he turns hostile ... and the dialogue window goes away"): told that story (`HoboLines.Threat`), the answers go
  and only the triangle stays; Enter closes the talk and he turns on the player (`NpcTalk.Provoke`, `SwordsmanBrain.OnProvoked`: as if they had
  hit him, weapon out). Ending it any other way (Escape, E, walking off) sets him off all the same: my call, so nobody slips a threat by closing
  the window. In a session it goes through the server (`NetworkedCorpseLoot.TellProvoked`) to the machine that runs him.
- **Let's trade** opens the trade window (`TradeWindowView`), Steam's layout and colours: the inventory on the left with a tab for yours and his,
  "Your offer" and "Hobo's offer" on the right, Make offer. A tile is a stack with its count; a click puts one of it in the offer on its side, a
  click on an offered one takes it back. Twelve different things a side (`TradeOffer.MostKindsASide`, the tiles there are). Dying ends it, and
  a talk. He has everything on him (next section). He always accepts for now. What he is given he carries: he throws a
  traded bottle like his own, and it is found on his body if he falls. Only the player's bag is traded (not what they wear or hold); stacks go one
  by one. He carries twenty things at most (`CarriedLoot.Most`, what the window shows): more is "He can't carry that much".
- **Outfits** (`RandomOutfit`): every hobo is dressed at random a slot at a time (gloves, shirt, coat, trousers, shoes) from what the owner's four
  hobo characters wear: black fingerless gloves; the black or white T-shirt, or none (as hobo4); the green parka, the Brown Coat or the black coat;
  black jeans, khakis or grey jeans; the black-and-white or black sneakers. And the hoodies, every colourway but the white, in the shirt slot (owner,
  2026-12-01: "make it so hoodies are in the rotation for items hobos can spawn wearing, all the colorways except white";
  `DuelistBuilder.AlsoInTheRotation`; the brown one too, and the GB and Grey Sneakers in the shoes slot, all asked for that day): a hobo in a hoodie wears no coat over it (owner: "make it so hobos wear either parka or hoodie not both"; `RandomOutfit.Choose`). His painted skin, hair and beard stay his look's. The hood goes up
  only on brack guy, the bald one, in the Brown or black coat, half the time (`HoboBuilder.IsBald`).

## His weapon and clothes are his to trade (2026-12-03)

Owner, 2026-12-02: "make it so hobos outfits and weapons are in their items list when trading and you can give them new ones and takes their old ones
and they will use whatever is strongest as their primary. and same with clothes they will equip what they have so you can take their old ones and give
them new ones if you want them to wear the new ones. and later we when we make clothes have buffs they will chose to wear whatever is the best armor
as well but dont worry about that for now."

- **One list is all he has** (`CarriedLoot`): his weapon first, then what he wears, then his pockets. What he holds and wears is worked out from it
  (`NpcGear`), on every machine the same way, as it changes. The trade window marks his things "weapon" and "wearing".
- **Each thing keeps its state** (`Items/ItemToken`: the id, and after it how broken it is, its rounds, its contents, its print): his broken bottle is
  broken in the player's bag, a printed shirt keeps its print, a gun its rounds. `ItemToken.NameOf` is what windows call it ("Glass Bottle (broken)").
- **The strongest weapon is fought with** (`MeleeRanking`, best first): given a better one it is in his hand at once, or as soon as a swing or
  a throw under way is over. He fights with melee weapons only: guns, staffs and shields stay in his pocket (my call). Of one kind the first in the
  list is used, so the broken bottle goes before a whole one; one broken to nothing is followed by the next.
- **With no weapon left he uses his fists** (`SwordsmanBrain.Arming`, the player's own `MeleeAttacker`, `DuelistStyle.Fists`).
- **Of the clothes the first of each place is worn** (`NpcGear.Worn`), so he keeps what he has on till it is taken from him: to have him wear a new
  pair of trousers, take the old. A coat goes over a shirt, a hoodie and a coat are never worn together. Picking the best armour comes when clothes
  have buffs.
- **On his body** (`CorpseLoot`) each thing is listed once; the weapon in his hand has fallen beside him, one he never drew is in the list.
- **In a session** his owner's machine reports the list as it changes (it only ever goes down, or wears: `CarriesNoMoreThan` compares ids), the server
  checks trades against it (`IsSane`: real things in states they can be in) and tells everyone, late arrivals too.

Tests: `HoboGearTests`, `HoboGearPlayTests`, and the two-player trade test below. Pictures: `DialogueLookCapture.RenderATradeOfHisThings` (`trade-*.png`).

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
  the second's trade falls through and their items come back. So does the trade of a player still waiting when he is gone from the session
  (2026-12-03: they waited till it ended, and their items were lost). What the bag has no room for after all, one of a stack having been given
  for it, lies at the player's feet.

## The conversation screen (2026-12-01)

Owner, with a picture of a game's dialogue (a robot at the bottom left over a wide grey text box, grey answer boxes at the right): "make the
dialogue interface look something more like this, with the dude you are talking to on the left side with like the robot and grey boxes maybe
transparent grey. and the dialogue options how they are as well with orange being the selecting indicator"; then "make the dialogue and options
slide into frame from the right side and the guy on the left who you are talking to slide up from the bottom of the screen", "make them like 10%
smaller than the image i showed you" and "make the chat boxes and dialogue boxes have rounded corners".

- One look for every conversation (`UI/Hud/DialogueFrame`), Old Guy's (`DialogueBox`) and a hobo's (`TalkWindowView`), built in code on its own
  canvas (nothing on it is clicked): see-through grey boxes with rounded corners (`HudArt.RoundedBox`), the speaker's name on a tab above the text
  box, a bobbing triangle at its corner while there is more to read, the answers stacked at the right above it, the chosen one orange with dark text.
  Everything is about 10 % smaller than the owner's picture: the text box spans 90 % of the screen's width.
- The speaker (`SpeakerPortrait`) is a still picture of the NPC himself taken as the talk opens, head down to the chest, cut out of the world: his
  body put on the portrait layer for one render, as the HUD portrait is. (Lesson: a camera removed while still drawing into a picture takes the
  picture with it; let go of its target first.)
  Anything else kept on the portrait layer (the player's own body, which `PlayerHudBuilder` leaves there for good) is hidden for the shot
  (owner, 2026-12-01: "i can see myself visible in the picture of the person im talking to"; `SpeakerPortraitPlayTests`). He is framed by his
  standing height whatever his pose (2026-12-03: one bent double or knocked down had the camera come right up to his face, and a pole held upright
  made him small). That was the only way found for a face to come out stretched, as the owner saw once at speed; thirty pictures taken in the built
  game while sprinting, dashing, jumping and strafing up to a hobo were all sound.
  The picture is taken again 0.2 s and 0.8 s after the talk opens (`DialogueFrame.RetakeAfter`; owner, 2026-12-04: one hobo's picture showed
  his hair and what he held and nothing of his body or face, and was whole when the talk was opened again). Why the first one missed every
  skinned part of him was NOT found (nothing in the code switches them off, and it could not be made to happen): a later picture has always
  been whole, so two more are taken. If it shows again, look at what `PlayerHud.StillCopy` bakes in that opening frame.
- The text box and the answers slide in from the right, the speaker rises from the bottom (`DialogueSlide`: eased out, the answers a moment apart);
  an answer leading straight into more talk only turns them round, nothing slides out and back.
- Talking holds nothing (`Conversation`): the pause menu and the chat ask it whether Escape or Enter was the conversation's. Old Guy's talk ends
  on Escape or when the player who started it is past 6 m (`UniqueNpc.LeaveRange`), a hobo's past 8 m.
- The multiplayer chat's typing box has the same rounded corners.
- Once a hobo has told this player his story, "Tell me about yourself" is greyed out in every talk with him after (`NpcTalk.ToldHisStory`,
  `DialogueFrame.Spend`: a fainter grey and dim words, a paler orange when chosen). It can still be taken: it only shows it was (owner,
  2026-12-01: "that dialogue option becomes greyed out not so you can press it anymore it just visually shows you already did").

Tests: `ConversationLookTests`, `DialogueBoxTests`, `TalkingStaysFreePlayTests` (the body walks through a talk; arrows, Enter, orange; Escape and
walking away end it; the speaker is shown). Pictures: `DialogueLookCapture` (`dialogue-*.png`).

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
