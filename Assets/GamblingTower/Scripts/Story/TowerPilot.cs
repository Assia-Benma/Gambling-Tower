#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Linq;
using UnityEngine;

public static class TowerPilot
{
    public static int Move(TowerRun r)
    {
        var c=r.round;
        if(r.PokerShowdown)return -1;
        if(r.Speed)return r.task switch{
            SprintTask.Cups=>r.preview?3:r.empty?(r.ball+1)%3:r.ball,
            SprintTask.Slots=>r.step==3?0:Array.IndexOf(r.reels,-1),
            _=>r.answer
        };
        switch(r.level)
        {
            case 0:
                if(c.WaitingForMemoryReset)return -1;
                int first=Array.FindIndex(c.matched,b=>!b);
                return c.revealed[first]?Array.LastIndexOf(c.memory,c.memory[first]):first;
            case 1:return 0;
            case 2:return 0;
            case 3:
                for(int i=0;i<5;i++)
                    if(!c.pokerSelection[i] && CasinoRound.Rank(c.player[i])<11 &&
                        c.player.Count(a=>CasinoRound.Rank(a)==CasinoRound.Rank(c.player[i]))==1)return i;
                return -1;
            case 4:return -1;
            case 5:return c.player.FindIndex(c.CanPlayPresident);
            case 6:return r.score>r.house?1:0;
            case 7:return r.moves%3;
            default:return r.answer;
        }
    }
    public static string Control(TowerRun r)=>r.page switch{
        TowerPage.Menu=>"new", TowerPage.Play=>!r.Speed && !r.PokerShowdown && r.taunt<0?"face"+r.level%5:"play"+Move(r),_=>"next"};
}
#endif
