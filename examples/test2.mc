class Test
{
    void calc()
    {
        val a = 42;
        val b = 14;
        var c: int;
        
        hui (a < b * 3)
        {
            c = (a - b) * (b + a);
        }
        else hui (a > b)
        {
            c = 45 / a - 17 * b;
        }
        else
        {
            c = 13;
            return;
        }
        
        c += b / 2;
        
        while (c > 0)
        {
            c--;
        }
    }
}


