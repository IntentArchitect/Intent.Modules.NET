using System;
using System.Collections.Generic;
using System.Linq;
using Intent.Engine;
using Intent.Modules.AspNetCore.DistributedCaching.Settings;
using Intent.Modules.AspNetCore.DistributedCaching.Templates.DistributedCacheWithUnitOfWorkInterface;
using Intent.Modules.Common;
using Intent.Modules.Common.CSharp.Builder;
using Intent.Modules.Common.CSharp.Configuration;
using Intent.Modules.Common.CSharp.DependencyInjection;
using Intent.Modules.Common.CSharp.Templates;
using Intent.Modules.Common.Templates;
using Intent.Modules.Constants;
using Intent.RoslynWeaver.Attributes;
using Intent.Templates;

[assembly: DefaultIntentManaged(Mode.Fully)]
[assembly: IntentTemplate("Intent.ModuleBuilder.CSharp.Templates.CSharpTemplatePartial", Version = "1.0")]

namespace Intent.Modules.AspNetCore.DistributedCaching.Templates.DistributedCacheWithUnitOfWork
{
    [IntentManaged(Mode.Fully, Body = Mode.Merge)]
    public partial class DistributedCacheWithUnitOfWorkTemplate : CSharpTemplateBase<object>, ICSharpFileBuilderTemplate
    {
        public const string TemplateId = "Intent.AspNetCore.DistributedCaching.DistributedCacheWithUnitOfWork";

        [IntentManaged(Mode.Fully, Body = Mode.Ignore)]
        public DistributedCacheWithUnitOfWorkTemplate(IOutputTarget outputTarget, object model = null) : base(TemplateId, outputTarget, model)
        {
            // Design (see CONTEXT.md): each EnableUnitOfWork() call pushes its own scope onto an AsyncLocal chain.
            // Writes inside a scope are queued in that scope. SaveChangesAsync() on a nested scope moves its queue into
            // the nearest active enclosing scope; only the outermost scope writes to the cache, after its commit, with
            // no cancellation and with each failure logged rather than thrown. A scope disposed without saving discards
            // its own writes only.
            CSharpFile = new CSharpFile(this.GetNamespace(), this.GetFolderPath())
                .AddUsing("System")
                .AddUsing("System.Collections.Concurrent")
                .AddUsing("System.Threading")
                .AddUsing("System.Threading.Tasks")
                .AddUsing("Microsoft.Extensions.Caching.Distributed")
                .AddUsing("Microsoft.Extensions.Logging")
                .AddClass($"DistributedCacheWithUnitOfWork", @class =>
                {
                    @class.ImplementsInterface(this.GetDistributedCacheWithUnitOfWorkInterfaceName());
                    @class.AddField("AsyncLocal<ScopedData?>", "_scopedData", f => f.PrivateReadOnly().WithAssignment(new CSharpStatement("new AsyncLocal<ScopedData?>()")));

                    @class.AddConstructor(ctor =>
                    {
                        ctor.AddParameter("IDistributedCache", "distributedCache", p => p.IntroduceReadonlyField());
                        ctor.AddParameter("ILogger<DistributedCacheWithUnitOfWork>", "logger", p => p.IntroduceReadonlyField());
                    });

                    @class.AddMethod("IDisposable", "EnableUnitOfWork", method =>
                    {
                        method.AddStatement("var scope = new ScopedData(_scopedData.Value, EndScope);");
                        method.AddStatement("_scopedData.Value = scope;");
                        method.AddStatement("return scope;", s => s.SeparatedFromPrevious());
                    });

                    @class.AddMethod("byte[]?", "Get", method =>
                    {
                        method.AddParameter("string", "key");

                        method.AddIfStatement("TryGetPendingValue(key, out var value)", @if =>
                        {
                            @if.AddStatement("return value;");
                        });

                        method.AddStatement("return _distributedCache.Get(key);", s => s.SeparatedFromPrevious());
                    });

                    @class.AddMethod("byte[]?", "GetAsync", method =>
                    {
                        method.Async();
                        method.AddParameter("string", "key");
                        method.AddOptionalCancellationTokenParameter("token");

                        method.AddIfStatement("TryGetPendingValue(key, out var value)", @if =>
                        {
                            @if.AddStatement("return value;");
                        });

                        method.AddStatement("return await _distributedCache.GetAsync(key, token);", s => s.SeparatedFromPrevious());
                    });

                    @class.AddMethod("void", "Set", method =>
                    {
                        method.AddParameter("string", "key");
                        method.AddParameter("byte[]", "value");
                        method.AddParameter("DistributedCacheEntryOptions", "options");

                        AddSetArgumentChecks(method);
                        method.AddStatement("var scope = GetActiveScope();", s => s.SeparatedFromPrevious());
                        method.AddIfStatement("scope == null", @if =>
                        {
                            @if.AddStatement("_distributedCache.Set(key, value, options);");
                            @if.AddStatement("return;");
                        });

                        method.AddStatement("scope.Defer(nameof(Set), key, cancellationToken => _distributedCache.SetAsync(key, value, options, cancellationToken));", s => s.SeparatedFromPrevious());
                        method.AddStatement("scope.PendingValues[key] = value;");
                    });

                    @class.AddMethod("void", "SetAsync", method =>
                    {
                        method.Async();
                        method.AddParameter("string", "key");
                        method.AddParameter("byte[]", "value");
                        method.AddParameter("DistributedCacheEntryOptions", "options");
                        method.AddOptionalCancellationTokenParameter("token");

                        AddSetArgumentChecks(method);
                        method.AddStatement("var scope = GetActiveScope();", s => s.SeparatedFromPrevious());
                        method.AddIfStatement("scope == null", @if =>
                        {
                            @if.AddStatement("await _distributedCache.SetAsync(key, value, options, token);");
                            @if.AddStatement("return;");
                        });

                        method.AddStatement("scope.Defer(nameof(Set), key, cancellationToken => _distributedCache.SetAsync(key, value, options, cancellationToken));", s => s.SeparatedFromPrevious());
                        method.AddStatement("scope.PendingValues[key] = value;");
                    });

                    @class.AddMethod("void", "Refresh", method =>
                    {
                        method.AddParameter("string", "key");

                        method.AddStatement("ThrowIfNull(key, nameof(key));");
                        method.AddStatement("var scope = GetActiveScope();", s => s.SeparatedFromPrevious());
                        method.AddIfStatement("scope == null", @if =>
                        {
                            @if.AddStatement("_distributedCache.Refresh(key);");
                            @if.AddStatement("return;");
                        });

                        method.AddStatement("scope.Defer(nameof(Refresh), key, cancellationToken => _distributedCache.RefreshAsync(key, cancellationToken));", s => s.SeparatedFromPrevious());
                    });

                    @class.AddMethod("void", "RefreshAsync", method =>
                    {
                        method.Async();
                        method.AddParameter("string", "key");
                        method.AddOptionalCancellationTokenParameter("token");

                        method.AddStatement("ThrowIfNull(key, nameof(key));");
                        method.AddStatement("var scope = GetActiveScope();", s => s.SeparatedFromPrevious());
                        method.AddIfStatement("scope == null", @if =>
                        {
                            @if.AddStatement("await _distributedCache.RefreshAsync(key, token);");
                            @if.AddStatement("return;");
                        });

                        method.AddStatement("scope.Defer(nameof(Refresh), key, cancellationToken => _distributedCache.RefreshAsync(key, cancellationToken));", s => s.SeparatedFromPrevious());
                    });

                    @class.AddMethod("void", "Remove", method =>
                    {
                        method.AddParameter("string", "key");

                        method.AddStatement("ThrowIfNull(key, nameof(key));");
                        method.AddStatement("var scope = GetActiveScope();", s => s.SeparatedFromPrevious());
                        method.AddIfStatement("scope == null", @if =>
                        {
                            @if.AddStatement("_distributedCache.Remove(key);");
                            @if.AddStatement("return;");
                        });

                        method.AddStatement("scope.Defer(nameof(Remove), key, cancellationToken => _distributedCache.RemoveAsync(key, cancellationToken));", s => s.SeparatedFromPrevious());
                        method.AddStatement("scope.PendingValues[key] = null;");
                    });

                    @class.AddMethod("void", "RemoveAsync", method =>
                    {
                        method.Async();
                        method.AddParameter("string", "key");
                        method.AddOptionalCancellationTokenParameter("token");

                        method.AddStatement("ThrowIfNull(key, nameof(key));");
                        method.AddStatement("var scope = GetActiveScope();", s => s.SeparatedFromPrevious());
                        method.AddIfStatement("scope == null", @if =>
                        {
                            @if.AddStatement("await _distributedCache.RemoveAsync(key, token);");
                            @if.AddStatement("return;");
                        });

                        method.AddStatement("scope.Defer(nameof(Remove), key, cancellationToken => _distributedCache.RemoveAsync(key, cancellationToken));", s => s.SeparatedFromPrevious());
                        method.AddStatement("scope.PendingValues[key] = null;");
                    });

                    @class.AddMethod("void", "SaveChangesAsync", method =>
                    {
                        method.Async();
                        method.AddOptionalCancellationTokenParameter();

                        method.AddStatement("var scope = _scopedData.Value;");
                        method.AddIfStatement("scope == null || !scope.IsActive", @if =>
                        {
                            @if.AddStatement("return;");
                        });

                        method.AddStatement("// Mark the scope saved first: writes made from here on go to the enclosing scope, or straight to the cache.", s => s.SeparatedFromPrevious());
                        method.AddStatement("scope.Complete();");
                        method.AddStatement("var enclosingScope = FindActiveScope(scope.Parent);");

                        method.AddIfStatement("enclosingScope != null", @if =>
                        {
                            @if.AddStatement("// A nested unit of work only commits with the one enclosing it, so its writes move there.");
                            @if.AddStatement("scope.MoveTo(enclosingScope);");
                            @if.AddStatement("return;");
                        });

                        method.AddStatement("// The outermost unit of work has committed, so every queued action must run: the caller's cancellation", s => s.SeparatedFromPrevious());
                        method.AddStatement("// token is deliberately not used, and a failing action is logged so the remaining ones still run.");
                        method.AddWhileStatement("scope.Actions.TryDequeue(out var action)", @while =>
                        {
                            @while.SeparatedFromPrevious(false);
                            @while.AddTryBlock(tryBlock =>
                            {
                                tryBlock.AddStatement("await action.Execute(CancellationToken.None);");
                            });
                            @while.AddCatchBlock(catchBlock =>
                            {
                                catchBlock.WithExceptionType("Exception").WithParameterName("ex");
                                catchBlock.AddStatement(@"_logger.LogError(ex, ""Failed to {Operation} distributed cache key {Key} after the unit of work committed. The entry may be stale until it expires."", action.Operation, action.Key);");
                            });
                        });
                    });

                    @class.AddMethod("ScopedData?", "GetActiveScope", method =>
                    {
                        method.Private();
                        method.AddStatement("return FindActiveScope(_scopedData.Value);");
                    });

                    @class.AddMethod("ScopedData?", "FindActiveScope", method =>
                    {
                        method.Private().Static();
                        method.AddParameter("ScopedData?", "scope");

                        method.AddWhileStatement("scope != null && !scope.IsActive", @while =>
                        {
                            @while.AddStatement("scope = scope.Parent;");
                        });

                        method.AddStatement("return scope;", s => s.SeparatedFromPrevious());
                    });

                    @class.AddMethod("bool", "TryGetPendingValue", method =>
                    {
                        method.Private();
                        method.AddParameter("string", "key");
                        method.AddParameter("byte[]?", "value", p => p.WithOutParameterModifier());

                        method.AddStatement("var scope = GetActiveScope();");
                        method.AddWhileStatement("scope != null", @while =>
                        {
                            @while.AddIfStatement("scope.IsActive && scope.PendingValues.TryGetValue(key, out value)", @if =>
                            {
                                @if.AddStatement("return true;");
                            });

                            @while.AddStatement("scope = scope.Parent;", s => s.SeparatedFromPrevious());
                        });

                        method.AddStatement("value = null;", s => s.SeparatedFromPrevious());
                        method.AddStatement("return false;");
                    });

                    @class.AddMethod("void", "EndScope", method =>
                    {
                        method.Private();
                        method.AddParameter("ScopedData", "scope");

                        method.AddIfStatement("_scopedData.Value == scope", @if =>
                        {
                            @if.AddStatement("_scopedData.Value = scope.Parent;");
                        });
                    });

                    @class.AddMethod("void", "ThrowIfNull", method =>
                    {
                        method.Private().Static();
                        method.AddParameter("object?", "argument");
                        method.AddParameter("string", "parameterName");

                        method.AddIfStatement("argument == null", @if =>
                        {
                            @if.AddStatement("throw new ArgumentNullException(parameterName);");
                        });
                    });

                    @class.AddNestedClass("ScopedData", nestedClass =>
                    {
                        nestedClass.Private().Sealed().ImplementsInterface("IDisposable");
                        nestedClass.AddField("Action<ScopedData>", "_onDispose", f => f.PrivateReadOnly());
                        nestedClass.AddField("bool", "_completed", f => f.Private());
                        nestedClass.AddField("bool", "_disposed", f => f.Private());

                        nestedClass.AddConstructor(ctor =>
                        {
                            ctor.AddParameter("ScopedData?", "parent");
                            ctor.AddParameter("Action<ScopedData>", "onDispose");
                            ctor.AddStatement("Parent = parent;");
                            ctor.AddStatement("_onDispose = onDispose;");
                        });

                        nestedClass.AddProperty("ScopedData?", "Parent", p => p.WithoutSetter());
                        nestedClass.AddProperty("ConcurrentQueue<PendingAction>", "Actions", p =>
                        {
                            p.WithoutSetter();
                            p.WithInitialValue("new ConcurrentQueue<PendingAction>()");
                        });
                        nestedClass.AddProperty("ConcurrentDictionary<string, byte[]?>", "PendingValues", p =>
                        {
                            p.WithoutSetter();
                            p.WithInitialValue("new ConcurrentDictionary<string, byte[]?>()");
                        });
                        nestedClass.AddProperty("bool", "IsActive", p => p.WithoutSetter().Getter.WithExpressionImplementation("!_completed && !_disposed"));

                        nestedClass.AddMethod("void", "Defer", method =>
                        {
                            method.AddParameter("string", "operation");
                            method.AddParameter("string", "key");
                            method.AddParameter("Func<CancellationToken, Task>", "execute");
                            method.AddStatement("Actions.Enqueue(new PendingAction(operation, key, execute));");
                        });

                        nestedClass.AddMethod("void", "Complete", method => method.AddStatement("_completed = true;"));

                        nestedClass.AddMethod("void", "MoveTo", method =>
                        {
                            method.AddParameter("ScopedData", "target");

                            method.AddWhileStatement("Actions.TryDequeue(out var action)", @while =>
                            {
                                @while.AddStatement("target.Actions.Enqueue(action);");
                            });

                            method.AddForEachStatement("pendingValue", "PendingValues", @foreach =>
                            {
                                @foreach.AddStatement("target.PendingValues[pendingValue.Key] = pendingValue.Value;");
                            });
                        });

                        nestedClass.AddMethod("void", "Dispose", method =>
                        {
                            method.AddIfStatement("_disposed", @if =>
                            {
                                @if.AddStatement("return;");
                            });

                            method.AddStatement("_disposed = true;", s => s.SeparatedFromPrevious());
                            method.AddStatement("_onDispose(this);");
                            method.AddStatement("// Release what an unsaved scope queued: an inactive scope is never read again.", s => s.SeparatedFromPrevious());
                            method.AddWhileStatement("Actions.TryDequeue(out _)", @while => @while.SeparatedFromPrevious(false));
                            method.AddStatement("PendingValues.Clear();");
                        });
                    });

                    @class.AddNestedClass("PendingAction", nestedClass =>
                    {
                        nestedClass.Private().Sealed();

                        nestedClass.AddConstructor(ctor =>
                        {
                            ctor.AddParameter("string", "operation");
                            ctor.AddParameter("string", "key");
                            ctor.AddParameter("Func<CancellationToken, Task>", "execute");
                            ctor.AddStatement("Operation = operation;");
                            ctor.AddStatement("Key = key;");
                            ctor.AddStatement("Execute = execute;");
                        });

                        nestedClass.AddProperty("string", "Operation", p => p.WithoutSetter());
                        nestedClass.AddProperty("string", "Key", p => p.WithoutSetter());
                        nestedClass.AddProperty("Func<CancellationToken, Task>", "Execute", p => p.WithoutSetter());
                    });
                });
        }

        [IntentManaged(Mode.Ignore)]
        private static void AddSetArgumentChecks(CSharpClassMethod method)
        {
            // Checked up front so that a deferred write fails at the call, like an immediate one, instead of after commit.
            method.AddStatement("ThrowIfNull(key, nameof(key));");
            method.AddStatement("ThrowIfNull(value, nameof(value));");
            method.AddStatement("ThrowIfNull(options, nameof(options));");
        }

        public override void AfterTemplateRegistration()
        {
            base.AfterTemplateRegistration();


            var interfaceTemplate = ExecutionContext.FindTemplateInstance<IClassProvider>(DistributedCacheWithUnitOfWorkInterfaceTemplate.TemplateId);

            ExecutionContext.EventDispatcher.Publish(ContainerRegistrationRequest
                .ToRegister(this)
                .WithSingletonLifeTime()
                .ForConcern("Infrastructure")
                .ForInterface(interfaceTemplate)
                .HasDependency(interfaceTemplate));

            var template = ExecutionContext.FindTemplateInstance<ICSharpFileBuilderTemplate>(TemplateRoles.Infrastructure.DependencyInjection);
            if (template == null)
            {
                return;
            }

            if (ExecutionContext.Settings.GetDistributedCachingSettings().Provider().AsEnum() == DistributedCachingSettings.ProviderOptionsEnum.StackExchangeRedis)
            {
                ExecutionContext.EventDispatcher.Publish(new InfrastructureRegisteredEvent(Infrastructure.Redis.Name)
                    .WithProperty(Infrastructure.Redis.Property.ConnectionStringSettingPath, "ConnectionStrings:RedisCache"));
            }

            template.CSharpFile.OnBuild(file =>
            {
                var method = file.Classes.First().FindMethod("AddInfrastructure");

                switch (ExecutionContext.Settings.GetDistributedCachingSettings().Provider().AsEnum())
                {
                    case DistributedCachingSettings.ProviderOptionsEnum.Memory:
                        template.AddNugetDependency(NugetPackages.MicrosoftExtensionsCachingMemory(template.OutputTarget));
                        method.AddStatement("services.AddDistributedMemoryCache();");
                        break;
                    case DistributedCachingSettings.ProviderOptionsEnum.StackExchangeRedis:
                        method.AddInvocationStatement("services.AddStackExchangeRedisCache", invocation =>
                        {
                            template.AddNugetDependency(NugetPackages.MicrosoftExtensionsCachingStackExchangeRedis(template.OutputTarget));

                            invocation.AddArgument(new CSharpLambdaBlock("options"), argument =>
                            {
                                ((CSharpLambdaBlock)argument).AddStatement("options.Configuration = configuration.GetConnectionString(\"RedisCache\");");
                            });

                            this.ApplyAppSetting("ConnectionStrings:RedisCache", "localhost:6379");
                        });
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }, 10);
        }

        [IntentManaged(Mode.Fully)]
        public CSharpFile CSharpFile { get; }

        [IntentManaged(Mode.Fully)]
        protected override CSharpFileConfig DefineFileConfig()
        {
            return CSharpFile.GetConfig();
        }

        [IntentManaged(Mode.Fully)]
        public override string TransformText()
        {
            return CSharpFile.ToString();
        }
    }
}
