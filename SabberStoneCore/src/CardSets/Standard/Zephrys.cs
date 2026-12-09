// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.src.Loader;
using SabberStoneCore.Tasks.SimpleTasks;

namespace SabberStoneCore.CardSets.Standard
{
    internal static partial class CraftHandCardsGen
    {
        private static readonly Dictionary<string,int> FaceDamage = new Dictionary<string,int> {
            {"CS2_008",1},{"CS2_012",4},{"DS1_185",2},{"EX1_539",3},
            {"CS2_029",6},{"EX1_279",10},{"CS2_093",2},{"EX1_124",4},
            {"EX1_134",3},{"CS2_042",4},{"CS2_037",1},{"EX1_241",5},
            {"EX1_238",3},{"CS2_064",1},{"CS2_062",3},{"EX1_308",4},{"BT_495",4}
        };

        private static void AddZephrys(IDictionary<string,CardDef> cards)
        {
            // Dependencies keep all 143 native candidates playable; no Implemented filtering of the pool.
            cards["BT_495"] = new CardDef(new Dictionary<PlayReq,int> {
                {PlayReq.REQ_TARGET_IF_AVAILABLE,0} },new Power {
                PowerTask=new CustomTask((g,c,s,t,st)=> {
                    if(c.Hero.NumAttacksThisTurn>0 && t is ICharacter target)
                        Generic.DamageCharFunc((IPlayable)s,target,4,false);
                }) });
            cards["BT_512"] = Effect(new AddEnchantmentTask("BT_512e",EntityType.HERO));
            cards["BT_512e"] = new CardDef(new Power { Enchant=new Enchant(Effects.Attack_N(8)){IsOneTurnEffect=true} });
            cards["BT_740"] = Effect(new CustomTask((g,c,s,t,st)=> {
                Minion[] targets=c.Opponent.BoardZone.GetAll().Where(m=>m.Card.Type==CardType.MINION && !m.Untouchable)
                    .OrderBy(_=>g.Random.Next()).Take(2).ToArray();
                if(targets.Length>1)g.OnRandomHappened(true);
                foreach(Minion m in targets)Generic.DamageCharFunc((IPlayable)s,m,2,true);
            }));
            cards["EX1_195"] = new CardDef(new Dictionary<PlayReq,int> {
                {PlayReq.REQ_TARGET_IF_AVAILABLE,0},{PlayReq.REQ_MINION_TARGET,0},{PlayReq.REQ_FRIENDLY_TARGET,0}
            },new Power { PowerTask=new AddEnchantmentTask("EX1_195e",EntityType.TARGET) });
            cards["EX1_195e"] = new CardDef(new Power {Enchant=new Enchant(Effects.Health_N(2))});
            cards["ULD_003"] = Effect(new CustomTask((g,c,s,t,st)=> {
                if(c.DeckZone.Select(p=>p.Card.Id).Distinct().Count()!=c.DeckZone.Count)return;
                Card[] result = SelectZephrysCards(g, c);
                Generic.CreateChoiceCards(c,s,null,ChoiceType.GENERAL,ChoiceAction.HAND,result,null);
            }));
        }

    }
}
