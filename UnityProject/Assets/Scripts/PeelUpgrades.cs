using UnityEngine;

public partial class PeelGame
{
    sealed class Upgrade
    {
        public readonly string Name, Description;
        public readonly int Max, BaseCost, Group;
        public Upgrade(string name,string description,int max,int cost,int group)
        { Name=name; Description=description; Max=max; BaseCost=cost; Group=group; }
    }
    readonly Upgrade[] upgrades={
        new Upgrade("Широкий шпатель","Увеличивает ширину и длину полосы.",8,35,0),
        new Upgrade("Быстрые руки","Уменьшает паузу между отрывами.",8,30,0),
        new Upgrade("Удлинитель","Увеличивает дальность снятия на 1,5 м.",6,30,0),
        new Upgrade("Большой рюкзак","Добавляет 24 места для плёнки.",8,25,0),
        new Upgrade("Сортировка","Повышает цену каждой клетки на 2 жетона.",6,60,0),
        new Upgrade("Быстрый шаг","Увеличивает скорость бега на 0,65 м/с.",5,40,0),
        new Upgrade("Мощный привод","Катушки снимают больше за цикл.",5,90,1),
        new Upgrade("Частый цикл","Катушки работают быстрее.",5,85,1),
        new Upgrade("Дальний захват","Увеличивает радиус работы на 5 м.",5,75,1),
        new Upgrade("Сеть катушек","Позволяет поставить ещё 4 катушки.",4,110,1),
        new Upgrade("Двойной резак","Расширяет полосу ещё на 2 клетки.",3,220,0),
        new Upgrade("Импульсный бур","ПКМ: снять квадрат. Зарядка 1,5 с.",3,300,0),
        new Upgrade("Дрон-курьер","Сам продаёт полный рюкзак.",1,450,1)
    };
    int UpgradeLevel(int i)
    {
        switch(i)
        {
            case 0:return data.tool; case 1:return data.speed; case 2:return data.reach;
            case 3:return data.capacity; case 4:return data.value; case 5:return data.sprint;
            case 6:return data.motorPower; case 7:return data.motorSpeed;
            case 8:return data.motorRange; case 9:return data.motorSlots; case 10:return data.cutter; case 11:return data.drill; default:return data.courier;
        }
    }
    void SetUpgradeLevel(int i,int level)
    {
        switch(i)
        {
            case 0:data.tool=level;break; case 1:data.speed=level;break; case 2:data.reach=level;break;
            case 3:data.capacity=level;break; case 4:data.value=level;break; case 5:data.sprint=level;break;
            case 6:data.motorPower=level;break; case 7:data.motorSpeed=level;break;
            case 8:data.motorRange=level;break; case 9:data.motorSlots=level;break; case 10:data.cutter=level;break; case 11:data.drill=level;break; case 12:data.courier=level;break;
        }
    }
    int UpgradeCost(int i) => Mathf.CeilToInt(upgrades[i].BaseCost*Mathf.Pow(1.72f,UpgradeLevel(i)));
    void BuyUpgrade(int i)
    {
        int level=UpgradeLevel(i), cost=UpgradeCost(i);
        if(level>=upgrades[i].Max || data.coins<cost) return;
        data.coins-=cost; SetUpgradeLevel(i,level+1);
        Say("Улучшено: "+upgrades[i].Name); PlaySound(coinSound); Save();
    }
}
