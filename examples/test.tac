class Test .private
    .ctor Test::Test ()
    {
    }
    double Test::fun (int x)
    {
      t.0 = add x 4
      val = t.0
      switch[if]
      {
        t.1 = greater x 0
        if[t.1]
        {
          t.2 = call fun val
          t.3 = add t.2 x
          res = t.3
        }
        t.4 = lower x 0
        elseif[t.4]
        {
          res = 0
        }
        else[]
        {
          t.5 = add res 1
          res = t.5
        }
      }
    }
    void Test::testf ()
    {
      b = 23
      c = 45
      c = 34
      b = c
      number = b
    }
class Another .private
    .ctor Another::Another ()
    {
    }
    void Another::print (string str)
    {
      t.0 = call Sample 42
      t.1 = unknown t.0
      s = t.1
      t.2 = call Wrapper
      t.3 = unknown t.2
      w = t.3
      t.4 = member w sample
      t.5 = member t.4 GetOther
      t.6 = call t.5
    }
    void Another::Func (byte b)
    {
      t.0 = call Test
      t.1 = unknown t.0
      test = t.1
      t.2 = member test fun
      t.3 = call t.2 3
      switch[while]
      {
        while[true]
        {
          t.4 = call print "hello"
        }
      }
    }
    Test Another::GetTest ()
    {
      t.0 = call Test
      t.1 = unknown t.0
       = ret 
    }
class Wrapper .private
    .ctor Wrapper::Wrapper ()
    {
    }
class Sample .private
    .ctor Sample::Sample (int a)
    {
      t.0 = call GetOther
    }
    Another Sample::GetOther ()
    {
      t.0 = call Another
      t.1 = unknown t.0
       = ret 
    }