# ILRunner

The first (ever) dotnet "runtime" that:

- / does not implement gc and bcl.

- ? runs on existing dotnet runtime, 

- \+ and can interact with it.

- \+ builtin debug support.

- \-\-\- cecil based 😭.

  - / MonoMod.Utils based.

- \- no plans to improve its hacking bad performance.


## usage 

### initialize engine

nothing todo.

### create a method to run

```cs
// first, get a valid cecil method.
Cecil.MethodDefinition cecil = ...;

RunnerFactory method = new(cecil);
```

### run

```cs
System.Reflection.MethodInfo m = method.FakeEntry;

m.Invoke(...);
```

### prepare debugger

```cs
partial class MyDebugger : DebuggerBase;
```

### add debugger to method

```cs
method.AddDebugger(context => new MyDebugger());
```

### update debugger to actually pause when...

before you could do it, read the concept section.

#### concept

`RunnerFactory` is the entry maker.

`ILExecutionContext` is an executing method context, provides accessibility to anything a method needs. It's pooled.

#### for example

For example, pause at the first line of the method.

```cs
partial class MyDebugger : DebuggerBase
{
    // controlled externally.
    internal volatile bool continue;

    protected override void BeforeExecute(ILExecutionContext context, ResolvedInstruction cur)
    {
        if (context.ProgramCounter == 0)
        {
            while (!continue)
            {
                // ...
                Thread.Sleep(1);
            }
        }
    }

    // refer to DebuggerBase class comment.
}
```


For example, pause when first time in this call, loc0 is assigned.

```cs
partial class MyDebugger : DebuggerBase
{
    bool isNull;

    protected override void Preparing(ILExecutionContext context)
    {
        isNull = true; // obviously
    }

    protected override void BeforeExecute(ILExecutionContext context, ResolvedInstruction cur)
    {
        if (context.Variables[0].ReadValueAnyway<object>() is not null && isNull is true)
        {
            isNull = false;
            // ...
        }
    }
}
```

## what's the point

well, no.

------

actually, i have a good idea.
