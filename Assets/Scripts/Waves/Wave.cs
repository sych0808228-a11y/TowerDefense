using System.Collections.Generic;

namespace Realm
{
    public sealed class Wave
    {
        public readonly Breed[] Order;
        public readonly string Intel;
        public readonly float Gap;
        public Wave(int number,int map)
        {
            var order=new List<Breed>();
            int knights=number<3?0:number-2;
            int wolves=number<2?0:number+map%4;
            int goblins=8+number;
            if(number==4||number==8)wolves+=6;
            if(number==10||number==5&&map%6>=3)order.Add(Breed.Ogre);
            for(int i=0;i<goblins;i++)
            {
                if(i<knights)order.Add(Breed.Knight);
                order.Add(Breed.Goblin);
            }
            for(int i=0;i<wolves;i++)order.Add(Breed.Wolf);
            if(map%3==1)order.Reverse();
            if(map%3==2&&number>1)
            {
                var pack=order.GetRange(order.Count-wolves,wolves);
                order.RemoveRange(order.Count-wolves,wolves);
                order.InsertRange(order.Count/2,pack);
            }
            Order=order.ToArray();
            Gap=1.04f-number*.057f;
            Intel=(order.Contains(Breed.Ogre)?"БОСС   ":"")+$"Гоблины ×{goblins}"+
                (knights>0?$"   Латники ×{knights}":"")+(wolves>0?$"   Волки ×{wolves}":"");
        }
    }
}
