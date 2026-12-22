using System.Linq;
static void Check(bool ok){if(!ok)throw new Exception();}
int moons=0;
for(int n=0;n<1000;n++){
 var g=new Hearts();
 for(int r=0;r<4;r++){
 g.Deal();Check(g.Captured.All(h=>h.Count==0));
 if(g.Shift!=0)g.Pass(g.Hands[0].Take(3).ToArray());
 Check(g.Hands.SelectMany(h=>h).Distinct().Count()==52&&g.Legal().SequenceEqual(new[]{0}));
 for(int t=0;t<13;t++){
 for(int i=0;i<4;i++){
 int c=g.Cpu();
 var h=g.Hands[g.Turn];
 if(i==0&&!g.Broken&&h.Any(x=>x<39))Check(c<39);
 if(i!=0&&h.Any(x=>x/13==g.Trick[0].card/13))Check(c/13==g.Trick[0].card/13);
 g.Play(c);
 }
 var winner=g.Trick.Where(x=>x.card/13==g.Trick[0].card/13).OrderBy(x=>x.card).Last().seat;
 var cards=g.Trick.Select(x=>x.card).Where(x=>x==36||x>=39).ToArray();
 g.Collect();Check(g.Turn==winner&&cards.All(g.Captured[winner].Contains));
 }
 Check(g.Captured.SelectMany(h=>h).Distinct().Count()==14);
 if(g.Moon>=0){moons++;Check(g.Points.Sum()==78&&g.Captured[g.Moon].Count==14);}else Check(g.Points.Sum()==26);
 }
}
Console.WriteLine($"4000 rounds passed. Moons: {moons}");
