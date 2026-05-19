# ILRunner

（有史以来）首个具备以下特性的 dotnet "运行时"：

- / 不实现 GC 和 BCL。

- ? 运行在现有 dotnet 运行时之上，

- \+ 且能与它交互。

- \+ 内置调试支持。

- \-\-\- 基于 cecil 实现 😭。

  - / 同时基于 MonoMod.Utils。 

- \- 性能极差，且没有任何改进计划。

## 使用 

### 初始化

不需要初始化。

### 创建一个方法

```cs
// 首先，取得一个合法的 cecil 方法
Cecil.MethodDefinition cecil = ...;

RunnerFactory method = new(cecil);
```

### 运行方法

```cs
System.Reflection.MethodInfo m = method.FakeEntry;

m.Invoke(...);
```

### 准备调试器

```cs
partial class MyDebugger : DebuggerBase;
```

### 添加调试器

```cs
method.AddDebugger(context => new MyDebugger());
```

### 实现调试器

实现之前，需要先阅读“概念”节。

#### 概念

`RunnerFactory` 是方法入口创建器。

`ILExecutionContext` 是执行方法的上下文。它提供了方法运行时需要的所有内容。已池化。

#### 实现示例

例如，在方法的第一行暂停：

```cs
partial class MyDebugger : DebuggerBase
{
    // 外部控制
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

例如，在方法本次调用内，局部变量[0]被写入非 null 值时暂停。

```cs
partial class MyDebugger : DebuggerBase
{
    bool isNull;

    protected override void Preparing(ILExecutionContext context)
    {
        isNull = true; // 显然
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

## 有什么用？

毛用没有。

------

事实上，我有一个好主意。
