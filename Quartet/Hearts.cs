using System;
using System.Linq;
using System.Collections.Generic;

// Pure game model. Seats run clockwise from the human at the bottom.
public sealed class Hearts
{
    public readonly List<int>[] Hands = {new(), new(), new(), new()};
    public readonly List<int>[] Captured = {new(), new(), new(), new()};
    public readonly List<(int seat,int card)> Trick = new();
    public readonly int[] Total = new int[4];
    public int[] Points = new int[4];
    public int Round, Turn, Completed, Moon;
    public bool Broken;
    public bool Over => Total.Max() >= 100;
    public int Shift => new[]{1,3,2,0}[(Round-1)%4];
    // Clubs, diamonds, spades, hearts. Within a suit the deuce is lowest.
    public static int Cost(int c) => c==36 ? 13 : c>=39 ? 1 : 0;
    public void Deal()
    {
        Round++; Completed=0; Broken=false; Moon=-1; Trick.Clear();
        Array.Clear(Points);
        int[] deck=Enumerable.Range(0,52).ToArray();
        Random.Shared.Shuffle(deck);
        for(int i=0;i<4;i++){
            Captured[i].Clear(); Hands[i].Clear();
            Hands[i].AddRange(deck.Skip(i*13).Take(13)); Hands[i].Sort();
        }
        Turn=Array.FindIndex(Hands,h=>h.Contains(0));
    }
    public void Pass(IEnumerable<int> chosen)
    {
        // Choose all outgoing cards before anyone can see incoming cards.
        int[][] give=Hands.Select(h=>h.OrderByDescending(c=>c%13+(c>=36&&c<39?30:Cost(c)>0?2:0)).Take(3).ToArray()).ToArray();
        give[0]=chosen.ToArray();
        for(int i=0;i<4;i++){
            Hands[i].RemoveAll(c=>give[i].Contains(c));
            Hands[i].AddRange(give[(i+4-Shift)%4]); Hands[i].Sort();
        }
        Turn=Array.FindIndex(Hands,h=>h.Contains(0));
    }
    public List<int> Legal()
    {
        var h=Hands[Turn];
        if(h.Contains(0))return new(){0};
        if(Trick.Count==0)return !Broken&&h.Any(c=>c<39)?h.FindAll(c=>c<39):h;
        var follow=h.FindAll(c=>c/13==Trick[0].card/13);
        if(follow.Count>0)return follow;
        return Completed==0&&h.Any(c=>Cost(c)==0)?h.FindAll(c=>Cost(c)==0):h;
    }
    public (int seat,int card) Winner => Trick.Where(t=>t.card/13==Trick[0].card/13).MaxBy(t=>t.card);
    public int Cpu()
    {
        var v=Legal().ToList();
        if(Trick.Count==0)return v.MinBy(c=>c%13);
        int top=Winner.card;
        if(v[0]/13!=top/13)return v.MaxBy(c=>Cost(c)*20+c%13);
        if(v.Min()<top)return v.Where(c=>c<top).Max();
        if(v.Count>1)v.Remove(36);
        return Trick.Count==3?v.Max():v.Min();
    }
    public void Play(int c)
    {
        if(!Legal().Contains(c))throw new InvalidOperationException("Illegal move");
        Hands[Turn].Remove(c); Trick.Add((Turn,c)); Broken|=c>=39;
        Turn=(Turn+1)%4;
    }
    public int Collect()
    {
        Turn=Winner.seat;
        var cards=Trick.Select(t=>t.card).Where(c=>Cost(c)>0).ToList();
        Captured[Turn].AddRange(cards);
        int p=cards.Sum(Cost); Points[Turn]+=p;
        Trick.Clear(); Completed++;
        // Preserve physical captures even when shooting the moon reverses scores.
        if(Completed==13){
            Moon=Array.IndexOf(Points,26);
            for(int i=0;i<4;i++){
                if(Moon>=0)Points[i]=i==Moon?0:26;
                Total[i]+=Points[i];
            }
        }
        return p;
    }
}
