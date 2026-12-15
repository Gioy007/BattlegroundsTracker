# Blizzard rules and stance on third-party trackers/overlays for Hearthstone (focus: Battlegrounds), as of December 2026

Scope note: research done 2026-12-15. The labels below separate three kinds of claim: **[OFFICIAL]** is Blizzard's own text or a statement attributed to Blizzard staff. **[TRACKER DEV]** is a statement by HearthSim/HSReplay/HDT, Firestone or another tracker author about their own tool. **[COMMUNITY]** is forum or Reddit opinion or a third-party summary. Older statements are dated and may have been superseded. The search tools available could not reach reddit.com, and several pages (hsreplay.net overlay page, the PC Gamer article bodies, firestoneapp.com) returned 403 or truncated text. Some items therefore rest on search-result snippets and are marked as such.

## 1. What the EULA / Terms of Use and Hearthstone-specific statements say (log files, memory, overlays, automation)

### Takeaway
The current Blizzard EULA (last revised 21 March 2024) prohibits, on paper, any "unauthorized" software that "intercepts, collects, reads, or mines" Platform information. Read literally, that covers deck trackers too. Blizzard has never formally authorized trackers in the EULA. Its practical stance, unchanged since 2014, has been tolerance of trackers that only repeat what "pencil and paper" could do, plus a firm line against modifying game files and automating play. The most precise official criterion is in the Tournament Player Handbook: the tracker may provide only information "obtainable from the player's perspective via observation of the unaugmented Hearthstone game interface."

### Cited Findings
- **[OFFICIAL] EULA, last revised 21 March 2024**, Section 1.C.ii prohibits: "cheats; i.e. methods not expressly authorized by Blizzard"; "bots; i.e. any code and/or software, not expressly authorized by Blizzard, that allows the automated control" of a game; "hacks; i.e. accessing or modifying the software of the Platform in any manner not expressly authorized"; and "any code and/or software, not expressly authorized by Blizzard, that can be used in connection with the Platform" to change gameplay or functionality. — [Blizzard EULA](https://www.blizzard.com/en-us/legal/08b946df-660a-40e4-a072-1fbde65173b1/blizzard-end-user-license-agreement)
- **[OFFICIAL] EULA 1.C.vi**: you may not "Use any unauthorized process or software that intercepts, collects, reads, or 'mines' information" generated or stored by the Platform. This is the clause that formally covers log-reading and memory-reading trackers. — [Blizzard EULA](https://www.blizzard.com/en-us/legal/08b946df-660a-40e4-a072-1fbde65173b1/blizzard-end-user-license-agreement)
- **[OFFICIAL] EULA 1.C.i**: no reverse engineering, deriving source code, modifying, disassembling, decompiling, or creating derivative works. **1.C.viii**: no intercepting, emulating or redirecting Blizzard's communication protocols, so packet sniffing is out. **2.A.ix**: no "work based on the Platform, except as expressly set forth". — [Blizzard EULA](https://www.blizzard.com/en-us/legal/08b946df-660a-40e4-a072-1fbde65173b1/blizzard-end-user-license-agreement)
- **[OFFICIAL] EULA 10.B.i**: violations of Section 1.C count as "serious violations". Blizzard "will be entitled to immediately terminate this Agreement", and graduated sanctions (temporary suspension, removal of stats/rankings, silencing) are also available. German residents have a different Section 14.4. — [Blizzard EULA](https://www.blizzard.com/en-us/legal/08b946df-660a-40e4-a072-1fbde65173b1/blizzard-end-user-license-agreement)
- **[OFFICIAL, ~2014, reported secondhand]** Ben Brode, then Hearthstone game director, said in a tweet reply about six months after the game's March 2014 release that "any app that duplicates what you can do with a pencil and paper already is fine." This has been the de facto community rule ever since. The original tweet was not retrieved; the wording comes from PC Gamer (5 June 2020) as quoted in search snippets. — [PC Gamer, "Hearthstone is over six years old and we're still waiting for an official deck tracker" (2020-06-05)](https://www.pcgamer.com/hearthstone-is-over-six-years-old-and-were-still-waiting-for-an-official-deck-tracker/)
- **[TRACKER DEV, ~2018]** HearthSim's then-CEO Andrew Wilson, per search snippets of PC Gamer's 18 July 2018 article: "We're actually very mindful of that paper and pencil tweet". The same snippets say HDT "has always adhered to Blizzard's (admittedly vague) guidance regarding third-party software extensions." The article body itself could not be fetched. — [PC Gamer, "How data analysis is helping Hearthstone players crush their opponents" (2018-07-18)](https://www.pcgamer.com/how-data-analysis-is-helping-hearthstone-players-crush-their-opponents/)
- **[OFFICIAL, 2 Nov 2015, may be superseded]** Blizzard told PCGamesN, about the HearthArena overlay: "Like any third party programs for Hearthstone, we can't condone or approve of their use." Also: "Our Terms of Use don't allow changing game files or automating game play." Blizzard declined further policy questions. — [PCGamesN (2015)](https://www.pcgamesn.com/hearthstone-heroes-of-warcraft/hearthstone-arena-overlay-blizzard-say-we-can-t-condone-or-approve-of-their-use)
- **[OFFICIAL] Hearthstone Tournament Player Handbook v2.5 (c. 2020; copyright 2019), Section 5.10(b)**: players may "at their sole risk and responsibility" use deck trackers in *online* tournament matches only if all four conditions hold: (i) the tournament does not prohibit them; (ii) use complies with the Handbook; (iii) use "complies with all of Blizzard's Website Terms, which include but are not limited to the Blizzard End User License Agreement"; (iv) "The Deck Tracker only provides information to the player that could otherwise be obtained from the player's perspective via observation of the unaugmented Hearthstone game interface." Section 7.11(iii) lists as cheating "play with software or hardware that grants extra information not normally provided by the game client." It exempts "Deck Trackers which meet all of the requirements" for online tournaments. — [Handbook v2.5 PDF](https://assets.blz-contentstack.com/v3/assets/bltc965041283bac56c/blt7180e70eed2edb7c/5f88cab321bd3d0cf67e06d6/Hearthstone_Tournament_Player_Handbook_v2.5.pdf) (text extracted locally from the PDF)
- **[OFFICIAL] The same Section 5.10 appears in the 2019 handbooks (v1.1, v1.2) and the 2022 handbook (v1.1)**, per search snippets. — [2019 Handbook v1.2](https://bnetcmsus-a.akamaihd.net/cms/content_entry_media/75/7528VLJ3TBYO1553301341641.pdf); [2022 Handbook v1.1](https://bnetcmsus-a.akamaihd.net/cms/kb_media/p1/P1TW48LLS6TC1641331825578.pdf)
- **[TRACKER DEV, 3 Aug 2026]** HearthSim cites "Hearthstone Tournament Player Handbook v2.6", Section 5.10 "Written Notes and Deck Tracking Software", as allowing trackers. It says HDT "fully complies with these rules." — [HearthSim Help Center (2026-08-03)](https://help.hearthsim.net/en/articles/4345072-can-i-use-hearthstone-deck-tracker-in-an-official-hearthstone-tournament)
- **[TRACKER DEV]** HSReplay's Battlegrounds overlay/FAQ page calls HDT "fully compliant with Blizzard's policies". It says HDT reads game log files and does not inject code or change the client. This comes from search snippets; the page returned 403 to direct fetch. — [HSReplay Battlegrounds overlay](https://hsreplay.net/battlegrounds/overlay/)
- **[COMMUNITY, unverified]** A developer on Blizzard's API forum reported that Blizzard Support confirmed third-party tools may read local game files provided they do not modify the client, automate gameplay, or read restricted process memory. I could not find this in any official Blizzard document. — [Blizzard API forum thread](https://us.forums.blizzard.com/en/blizzard/t/hearthstone-battlegrounds-%E2%80%94-official-api-for-personal-rating/60839) (from a search snippet)

### Inferences
- In practice there are two tests. (a) No modification, injection, automation, or protocol interception: this is stated in both the EULA and the 2015 statement. (b) Show only what the player could know from the unmodified client with pen and paper: this comes from the Brode tweet and Handbook 5.10(b)(iv). A tool that meets both is in the tolerated zone. It is still technically "unauthorized software" under EULA 1.C.vi, so its use is tolerated, not licensed.
- The Handbook criterion is a tournament rule, but it is the most precise official wording Blizzard has published. A developer who wants to stay safe should treat it as the design rule for in-game features.

### Gaps
- No standalone Blizzard "third-party tools policy" page for Hearthstone was found, unlike World of Warcraft's add-on policy.
- The original Brode tweet (URL and exact date) was not retrieved; the wording rests on PC Gamer's report.
- The text of Handbook v2.6, which HearthSim cites in 2026, was not retrieved. The 5.10 wording is assumed unchanged from v2.5, but this is unverified.

## 2. Bans for using trackers; official developer statements on acceptable use

### Takeaway
I found no documented case, official or credible news report, of Blizzard banning a player for running a passive deck tracker (HDT, Firestone, HSReplay) in normal play. Documented Hearthstone ban waves target bots/automation (e.g., November 2014) and exploits (e.g., Duels 2023/2024).

### Cited Findings
- **[OFFICIAL, 13 Nov 2014]** Blizzard (community manager Zeriyah) permanently banned "several thousand" accounts for third-party programs that "automate gameplay." It warned that accounts "found to be cheating in any form will be permanently closed without warning." Deck trackers are not mentioned. — [Hearthstone blog, "Continued Actions Against Botting in Hearthstone"](https://hearthstone.blizzard.com/en-us/blog/16782216)
- **[OFFICIAL] Exploit-related bans exist**, e.g., the patch 28.4 forum post "Account Bans for Duels Exploiting". The full text was not fetched; the title is from search results. — [Blizzard forum](https://us.forums.blizzard.com/en/hearthstone/t/119501/1)
- **[NEWS, ~2016]** Symantec found Hearthstone "add-ons"/cheat tools spiked with malware, including a backdoor posing as a deck tracker. This is a security risk for users of unofficial tools, not a ban case. — [CSO Online](https://www.csoonline.com/article/3031680/hearthstone-cheats-and-tools-spiked-with-malware.html); [Tom's Guide](https://www.tomsguide.com/us/hearthstone-add-ons-malware,news-22233.html)
- **[COMMUNITY, 2021]** In the forum thread "Battlegrounds 3rd Party Apps...Cheating?" (Aug 2021), page 1 has no Blizzard staff reply. One player argues users "won't get in trouble" because Blizzard would have acted by now. — [Blizzard forum](https://us.forums.blizzard.com/en/hearthstone/t/battlegrounds-3rd-party-appscheating/68478)
- **[COMMUNITY, 11 Nov 2024]** In the "Decktracker Exploit?" thread, players complain that trackers read hidden deck information (e.g., a randomized card list) from log files and call it "pure exploitation". There was no staff reply on page 3 and no Blizzard fix or ban was cited. — [Blizzard forum](https://us.forums.blizzard.com/en/hearthstone/t/decktracker-exploit/137709?page=3)
- **[TRACKER DEV, author's own claim]** The open-source bgtracker README states that "Blizzard has publicly said log-reading trackers are fine" and that no one has been banned for log reading. It calls bans for memory reading "unheard of" and names none. — [bgtracker README](https://github.com/BattlegroundsHelp/bgtracker)
- **[TRACKER DEV, effective 30 Nov 2026]** HDT removed its plugin system. It cited a "worrying trend" of "highly invasive" LLM-built tools that may "hook into your running game." It said it could no longer "maintain our promise of safety for players and the plugin system at the same time," and it mentioned the risk of "an account ban." It distinguishes "Passive Tools" (reading "log files or memory") from "Active Tools" (editing game files or "hooking" into the game process). — [HearthSim Help, "Why does HDT no longer support plugins?"](https://help.hearthsim.net/en/articles/18470784-why-does-hdt-no-longer-support-plugins)

### Inferences
- Ban risk tracks the active/passive line. Automation, injection/hooking and client modification are where enforcement and warnings concentrate. Passive observation has years of tolerance behind it.
- HDT's November 2026 plugin removal is the most recent signal of where the industry line sits. It was a tracker-developer decision, not a Blizzard statement.

### Gaps
- I found no official Blizzard statement after 2015 that explicitly addresses deck trackers in normal (non-tournament) play. Searches for later developer statements (e.g., in AMAs) returned nothing usable.
- Whether Blizzard has ever banned for a passive tracker could not be confirmed from reliable sources either way. The absence of reports is not proof.

## 3. Battlegrounds-specific restrictions and requests to tracker developers (HDT/HSReplay, Firestone)

### Takeaway
I could not verify any specific, dated instance of Blizzard asking HDT/HSReplay or Firestone to remove or change a Battlegrounds feature. Repeated targeted searches turned up no primary source (tracker blog, changelog, Blizzard post) or news report. This should be treated as an open gap, not as evidence that no such requests exist. What *is* documented is self-imposed design limits by the trackers. The most notable is Bob's Buddy showing combat odds only after combat starts. The trackers also keep features in line with the "information obtainable" rule.

### Cited Findings
- **[TRACKER DEV, 24 Apr 2020]** HSReplay's "Introducing Bob's Buddy" (the HDT Battlegrounds combat simulator) says it "only provides you with information about your combat performance after combat has begun" — "when you can no longer make any gameplay decisions." The article does **not** attribute this to a Blizzard request and does not say Blizzard approved the tool. It only says the team reports bugs it finds in Hearthstone to Blizzard. — [HSReplay article](https://articles.hsreplay.net/2020/04/24/introducing-bobs-buddy/); launch tweet [X/HSReplayNet](https://x.com/HSReplayNet/status/1255934850873167877)
- **[TRACKER DEV]** HearthSim's help page on Bob's Buddy refers to the settings under Overlay > Battlegrounds, including a "Show results during combat phase" option, per search snippet. — [HearthSim Help](https://help.hearthsim.net/en/articles/4106635-how-do-i-get-bob-s-buddy-to-show)
- **[TRACKER DEV]** HSReplay's current BG overlay shows each offered hero's average placement, tier and pick rate during hero selection, per search snippet. — [HSReplay BG overlay](https://hsreplay.net/battlegrounds/overlay/)
- **[COMMUNITY, ~late 2024]** Forum users say the HSReplay hero overlay no longer shows win % ("It's all average placements now"). No official reason was given, and the users don't say Blizzard asked for it. — [Blizzard forum](https://us.forums.blizzard.com/en/hearthstone/t/bg-heroes-are-with-at-least-10-win-rate-differences/139320?page=2)
- **[TRACKER DEV, 30 Nov 2026]** HDT now has these Battlegrounds features built in: lobby information ("Tavern Tier and most-used Minion Type" of other players); "Battlegrounds Rating (MMR), sourced from the official leaderboards, for other players in your lobby"; and an APM indicator. — [HearthSim Help](https://help.hearthsim.net/en/articles/18470784-why-does-hdt-no-longer-support-plugins)
- **[TRACKER DEV]** The third-party HDT plugin "BG Lobby Info" showed opponents' MMR by looking up their names on Blizzard's public leaderboard. Per search snippet, its README notes that the game itself does not show other players' ratings. — [hdt-bg-lobby-info](https://github.com/fidelitas1894/hdt-bg-lobby-info)
- **[TRACKER DEV]** A HearthSim/HSTracker issue proposes an *opt-in, off-by-default* lobby MMR display for the Mac tracker. It mentions that Tier7 (HSReplay's BG premium) covers lobby data. — [HSTracker issue #1461](https://github.com/HearthSim/HSTracker/issues/1461)
- **[TRACKER DEV]** HDT's Tier7 shows hero and composition stats at hero selection and game start. Bug reports confirm the feature exists and is active, e.g., issue #4570 and the "Battlegrounds composition stats fail to load" issue #4685. — [HDT issue #4570](https://github.com/HearthSim/Hearthstone-Deck-Tracker/issues/4570); [HDT issue #4685](https://github.com/hearthsim/hearthstone-deck-tracker/issues/4685)
- **[NEWS, 2020]** PC Gamer notes that Battlegrounds overlays showing "the odds of you winning or losing versus each opponent" can feel like they remove the fun. It adds that community responses to deck-tracker overlays in this mode have been "very positive, overall." — [PC Gamer (2020-06-05)](https://www.pcgamer.com/hearthstone-is-over-six-years-old-and-were-still-waiting-for-an-official-deck-tracker/) (from search snippet)
- **[COMMUNITY, ~2020]** The HearthPwn thread "Firestone - gone to far?" discusses trackers identifying generated cards when drawn. The poster says Blizzard "has been notified". There is no official outcome. — [HearthPwn](https://www.hearthpwn.com/forums/hearthstone-general/general-discussion/243605-firestone-gone-to-far)

### Inferences
- The features the major trackers currently ship are presumably tolerated by Blizzard, since they are widely used and have not been removed. That includes HSReplay, HDT and Tier7, which are long-running commercial products. Features:
  - pre-pick hero stats (average placement, not win rate);
  - comp/trinket stats;
  - opponents' last-seen boards;
  - lobby tribes/tavern tiers;
  - lobby MMR taken from the public leaderboard;
  - post-combat-start simulation.
- **Safe side.** Keep combat simulation display to after combat starts, as Bob's Buddy does. Show only information the client exposes to *this* player (last-seen boards, tribes in lobby, your own history). Present stats as aggregates (placement) rather than prescriptive "pick this" automation. Never act on the client.
- **Grey area.**
  - Anything shown during the recruit phase that predicts outcomes, i.e., running the simulator before combat.
  - Information derived from logs or memory that the UI hides, such as hidden pool/deck contents or randomized lists, the subject of the November 2024 complaint thread.
  - External data joined into the lobby view, such as opponents' MMR from leaderboards. That data is public, but it is not in the "unaugmented game interface."
  - In-game win-rate recommendations at decision points.
- If the developer remembers specific "Blizzard asked us to remove X" episodes (e.g., next-opponent prediction, recruit-phase simulation, minion pool counting), they need primary-source verification. None could be confirmed in this research.

### Gaps
- **Unverified:** any dated Blizzard request to HDT/HSReplay or Firestone to remove BG features. Candidate topics to check directly: next/last-opponent prediction, recruit-phase combat simulation, minion pool/copies-remaining counting, lobby MMR, hero/comp win-rate overlays. Checks should use the HSReplay article archive (articles.hsreplay.net), HDT CHANGELOG.md on GitHub, the Firestone Discord/changelog (Zero-to-Heroes/firestone on GitHub), and r/BobsTavern (not reachable by these tools).
- No 2024–2026 news coverage (Hearthstone Top Decks, Dexerto, Kotaku) of Blizzard BG tracker restrictions was found.
- The firestoneapp.com page content could not be retrieved (it returned only the title), so Firestone's own statements on Blizzard compliance are missing.

## 4. Overlays during gameplay vs. outside games; Duos

### Takeaway
Blizzard has published no rule that distinguishes in-game overlays from between-game stats. The only official test that matters for in-game display is the "unaugmented game interface" criterion. Stats shown outside a match (history, session recaps, meta stats) do not touch that test at all, which makes them the safest category. For Duos, the only official analog is the tournament rule forbidding extra information from a teammate beyond what the client provides. No Duos-specific tracker rule was found.

### Cited Findings
- **[OFFICIAL] Handbook 5.10(b)(iv)**: during play, a tracker may provide only information "obtainable from the player's perspective via observation of the unaugmented Hearthstone game interface." — [Handbook v2.5](https://assets.blz-contentstack.com/v3/assets/bltc965041283bac56c/blt7180e70eed2edb7c/5f88cab321bd3d0cf67e06d6/Hearthstone_Tournament_Player_Handbook_v2.5.pdf)
- **[OFFICIAL] Handbook 7.11**: in team tournament contexts, obtaining "extra information from a teammate that would not otherwise have been available to such person via the game client or Tournament-authorized team communication tools" is a violation. That includes "any sharing of one teammate's game client screen with the other teammate". This is the closest official analog for Duos tooling, written before Duos existed. — [Handbook v2.5](https://assets.blz-contentstack.com/v3/assets/bltc965041283bac56c/blt7180e70eed2edb7c/5f88cab321bd3d0cf67e06d6/Hearthstone_Tournament_Player_Handbook_v2.5.pdf)
- **[TRACKER DEV]** HDT says almost every feature works in Battlegrounds Duos (vendor marketing, per search snippet). — [hearthstonedecktracker.com](https://hearthstonedecktracker.com/)
- **[TRACKER DEV]** HearthSim describes HDT as letting players review matches after the game, which replaces manual note-taking. — [HearthSim Help (2026-08-03)](https://help.hearthsim.net/en/articles/4345072-can-i-use-hearthstone-deck-tracker-in-an-official-hearthstone-tournament)
- **[OFFICIAL, game-side]** In 2024 Blizzard temporarily disabled Duos to fix crashes. This is unrelated to trackers and is noted only to avoid confusion with search results. — [Blizzard forum](https://us.forums.blizzard.com/en/hearthstone/t/why-was-battlegrounds-duos-disabled/153901)
- **[TRACKER DEV]** The bgtracker README says overlays work in windowed and borderless modes, but true exclusive fullscreen "cannot work" without hooking the game. bgtracker refuses to hook the swap chain because that "means injecting code into Hearthstone." This is relevant to overlay technique. — [bgtracker README](https://github.com/BattlegroundsHelp/bgtracker)

### Inferences
- The lowest risk is post-game and between-game stats: personal history, placement averages, and hero/comp analysis on your own data. Next is in-game display of information the client already shows to this player. Highest risk is in-game display of hidden or derived information, or of anything the partner's client shows but yours doesn't (Duos).
- For Duos, a personal tracker should not show the partner's hidden information (e.g., the partner's hand or shop) beyond what the client shows you, even if it appears in your local log. Under the Handbook 7.11 analog that is "extra information."
- Overlays should be separate transparent top-most windows, not DirectX/swap-chain hooks. This is the line HDT draws between passive and active tools, and it matches EULA 1.C.ii.3 ("accessing or modifying the software").

### Gaps
- No official Blizzard statement on Duos and trackers was found.
- No official statement says whether between-game stats are treated differently from in-game overlays. This distinction is inferred.

## 5. Memory reading (HearthMirror / MindVision) and anti-cheat

### Takeaway
Memory reading is technically within the EULA prohibition ("reads... information stored by the Platform"). The EULA also explicitly reserves Blizzard's right to scan your machine's memory for unauthorized programs. Even so, the major trackers (HDT via HearthMirror, Firestone via its memory reader) have read memory for years with no confirmed ban. No public information was found about a Hearthstone-specific anti-cheat (Warden or other) that flags read-only memory access. Memory reading is a tolerated grey area, not an allowed practice.

### Cited Findings
- **[OFFICIAL] EULA Section 4, "Consent to Monitor"**: the Platform "MAY MONITOR YOUR COMPUTER, CONSOLE OR MOBILE DEVICE'S MEMORY FOR UNAUTHORIZED THIRD PARTY PROGRAMS RUNNING EITHER CONCURRENTLY WITH A GAME OR OUT OF PROCESS". It "MAY COMMUNICATE INFORMATION BACK TO BLIZZARD, INCLUDING WITHOUT LIMITATION YOUR ACCOUNT NAME", and Blizzard may act "WITH OR WITHOUT PRIOR NOTICE". — [Blizzard EULA (rev. 2024-03-21)](https://www.blizzard.com/en-us/legal/08b946df-660a-40e4-a072-1fbde65173b1/blizzard-end-user-license-agreement)
- **[OFFICIAL] EULA 1.C.vi** prohibits unauthorized software that "reads, or 'mines' information" stored by the Platform. — [Blizzard EULA](https://www.blizzard.com/en-us/legal/08b946df-660a-40e4-a072-1fbde65173b1/blizzard-end-user-license-agreement)
- **[TRACKER DEV, Nov 2026]** HearthSim explicitly lists memory reading as a "Passive Tool" technique, alongside log reading, and treats it as acceptable for HDT. The red line is "editing game files or... 'hooking' into the running game process." — [HearthSim Help](https://help.hearthsim.net/en/articles/18470784-why-does-hdt-no-longer-support-plugins)
- **[TRACKER DEV]** The bgtracker README says memory reading is "against the letter" of EULA §1.C.vi. It ships its memory reader as an opt-in, unbundled component, says established trackers use memory reading for some features, and says bans for it are "unheard of." — [bgtracker README](https://github.com/BattlegroundsHelp/bgtracker)
- **[COMMUNITY/technical, older]** Warden is Blizzard's anti-cheat, built for World of Warcraft. Older technical write-ups describe it reading memory at addresses it chooses and sending hashes to the server. Nothing found ties it to Hearthstone specifically. — [HackMag "Deceiving Blizzard Warden"](https://hackmag.com/uncategorized/deceiving-blizzard-warden); [WoW forum on monitoring](https://us.forums.blizzard.com/en/wow/t/im-curious-about-how-they-monitor-your-computer/707902)

### Inferences
- Read-only memory access (opening the process with read rights only, no writes, no injected DLL, no hooks) is what HDT and Firestone have done for years. If Blizzard enforced against it, the two most popular trackers would be the first targets. The practical risk to an individual user is therefore low, but it is not zero, and it is formally a breach.
- Log reading (Power.log / LoadingScreen.log, enabled through Hearthstone's own `log.config`) is safer than memory reading and should be the default data source. Memory reading should be limited to data that is also visible on screen, such as the lobby tribes or your own rating.

### Gaps
- I found no public information on whether Hearthstone ships Warden or any other client anti-cheat, or on what it detects.
- No official Blizzard statement specifically on HearthMirror or MindVision was found.

## 6. Data usage rules: Blizzard Game Data API, HearthstoneJSON, card art (personal non-commercial; notes for distribution)

### Takeaway
For a personal, non-commercial tool, using HearthstoneJSON data and card art carries little risk. HearthstoneJSON is "free to use... without restrictions," but the underlying data and art remain "Copyright © Blizzard Entertainment - All Rights Reserved." Distribution or monetization changes the picture. Commercial use of HearthstoneJSON requires contacting them. Blizzard's trademark guidelines limit use of Blizzard marks to non-commercial purposes. The Blizzard Developer API Terms (as quoted secondhand) forbid charging premiums for API-based features and are read as requiring that cached API data be refreshed or deleted within about 30 days.

### Cited Findings
- **[THIRD PARTY]** HearthstoneJSON: "All files are automatically converted from the game files." The site is CC0, but "The JSON files contain data that is Copyright © Blizzard Entertainment - All Rights Reserved," and "This website is not affiliated with Blizzard Entertainment." — [HearthstoneJSON](https://hearthstonejson.com/)
- **[THIRD PARTY]** HearthstoneJSON image docs: "You are free to use this API without restrictions"; "If you intend to use HearthstoneJSON for commercial purposes, please contact us." They ask apps to "avoid direct embedding on high-traffic websites, and instead re-host the images." — [HearthstoneJSON images docs](https://hearthstonejson.com/docs/images.html)
- **[OFFICIAL]** Blizzard Trademark Usage Guidelines: Blizzard Marks may be used only for non-commercial purposes, except as permitted by the applicable policy (per search snippet). — [Blizzard Trademark Guidelines](https://www.blizzard.com/legal/38fd0408-8431-469a-99bc-2cd9eb9462c8)
- **[OFFICIAL, quoted secondhand]** Blizzard Developer API Terms of Use Section 2(b): "Applications May Not Charge Premiums To Use The APIs." A developer asked for official clarification on whether a paid tier is allowed if lookups stay free; no official answer appears in the thread. — [Blizzard API forum](https://us.forums.blizzard.com/en/blizzard/t/clarification-on-section-2b-no-premiums%E2%80%94premiummember/59219)
- **[COMMUNITY interpretation]** A Drupal WoW project summarizes the terms as: "All Blizzard-sourced data must be refreshed or deleted within 30 days"; no charging for features that use Blizzard API data, no paywalling API-sourced content, no selling the data. — [drupal wow api-compliance](https://project.pages.drupalcode.org/wow/development/api-compliance/); see also [API data licensing thread](https://us.forums.blizzard.com/en/blizzard/t/api-data-licensing/11244)
- **[OFFICIAL] EULA 2.A.ix** restricts creating works "based on the Platform, except as expressly set forth." This is relevant if the tool redistributes extracted game assets. — [Blizzard EULA](https://www.blizzard.com/en-us/legal/08b946df-660a-40e4-a072-1fbde65173b1/blizzard-end-user-license-agreement)
- **[TRACKER DEV]** bgtracker notes that third-party stats sources (community/aggregator data) are owned by their collectors and that "none of them permit third-party redistribution." Its disclaimer reads "Not affiliated with or endorsed by Blizzard Entertainment," and it credits Hearthstone names and images to © Blizzard Entertainment, Inc. — [bgtracker README](https://github.com/BattlegroundsHelp/bgtracker)
- **[THIRD PARTY]** The community "hearthstone-card-images" archive states that all card images and names are copyrighted by Blizzard. Its MIT license covers only the repository's code. — [schmich/hearthstone-card-images](https://github.com/schmich/hearthstone-card-images)

### Inferences
- **Personal use:** fetch card data and art from HearthstoneJSON or the official Battle.net Hearthstone Game Data API and cache locally. Don't hotlink at scale. Avoid scraping HSReplay, Firestone or Tier7 stats; the HSReplay overlay pages returned 403 to automated fetch, and redistribution of aggregator stats is not permitted.
- **If distributed later:**
  - Ship no Blizzard assets in the binary; download at runtime from the official API or HearthstoneJSON.
  - Add a "not affiliated with Blizzard" disclaimer and avoid Blizzard logos.
  - Keep it free, or at least don't charge for API-derived features (Developer API ToS 2(b)).
  - Contact HearthstoneJSON for any commercial use.
  - Keep the tool passive: HDT now refuses to host "active" plugins, and if Blizzard ever acts, distributed tools are more visible targets.

### Gaps
- The current official text of the Blizzard Developer API Terms of Use (and its date) was not retrieved. Section 2(b) and the 30-day retention rule rest on forum quotes and community summaries.
- The terms covering art.hearthstonejson.com renders specifically (beyond the general notices) were not found.
- The bgtracker README claims that Blizzard "shipped their own tracker in 2024". I could not verify this; a search found no official announcement. It should be checked against 2024 Hearthstone patch notes before anyone relies on it.
