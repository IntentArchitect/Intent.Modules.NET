using System;
using System.Collections.ObjectModel;
using System.IO;
using Intent.Engine;
using Intent.Persistence.V2;
using Intent.Plugins;
using Intent.RoslynWeaver.Attributes;
using Intent.Utils;

[assembly: DefaultIntentManaged(Mode.Merge)]
[assembly: IntentTemplate("Intent.ModuleBuilder.Templates.Migrations.OnVersionMigration", Version = "1.0")]

namespace Intent.Modules.Common.DriftEngine.Migrations
{
    /// <summary>
    /// 2.0 replaces the Drift Check stereotype with rule elements, so updating from 1.x converts it (<see cref="DriftCheckConversion"/>).
    /// Its constructor takes only an injected service: a migration constructor that throws stops every migration in the application.
    /// </summary>
    public class Migration_02_00_00_Pre_00 : IModuleMigration
    {
        private readonly IPersistenceLoader _persistenceLoader;
        private readonly IApplicationConfigurationProvider _configurationProvider;

        public Migration_02_00_00_Pre_00(IPersistenceLoader persistenceLoader, IApplicationConfigurationProvider configurationProvider)
        {
            _persistenceLoader = persistenceLoader;
            _configurationProvider = configurationProvider;
        }

        [IntentFully]
        public string ModuleId => "Intent.Common.DriftEngine";
        [IntentFully]
        public string ModuleVersion => "2.0.0-pre.0";

        /// <summary>
        /// Converts and saves, logging a failure instead of throwing so Intent finishes the update. A Drift Check left in place
        /// is reported by every run until it is replaced (<c>config/driftCheck</c>).
        /// </summary>
        public void Up()
        {
            var application = _persistenceLoader.LoadCurrentApplication();
            try
            {
                // The code says which rule an exception goes under: where the type it names is declared.
                var config = _configurationProvider.GetApplicationConfig();
                var codeRoot = Path.GetFullPath(Path.Combine(config.DirectoryPath, config.OutputLocation));
                DriftCheckConversion.Convert(application, codeRoot, new MigrationLog(application.Name));
            }
            catch (Exception e)
            {
                Logging.Log.Failure($"Converting {application.Name}'s Drift Check to rule elements failed, so it is still in place and every Software Factory run reports it: {e.Message} " +
                                    "Replace it by hand: a Must Be Modelled rule on its Root Folder for its Opt-in Rules, with its exceptions as the rule's children.");
                Logging.Log.Debug(e.ToString());
            }
        }

        public void Down()
        {
            Logging.Log.Warning("Intent.Common.DriftEngine 1.x reads the Drift Check stereotype, not rule elements, and going back doesn't convert them. Restore the Drift Check from git, or set it up again.");
        }

        /// <summary>The conversion's log: each line goes to the update's output as it is added. A line starting <c>Warning: </c> is a warning.</summary>
        private sealed class MigrationLog : Collection<string>
        {
            private readonly string _application;

            public MigrationLog(string application) => _application = application;

            protected override void InsertItem(int index, string item)
            {
                base.InsertItem(index, item);
                if (item.StartsWith("Warning: ", StringComparison.Ordinal))
                {
                    Logging.Log.Warning($"[{_application}] {item["Warning: ".Length..]}");
                }
                else
                {
                    Logging.Log.Info($"[{_application}] {item}");
                }
            }
        }
    }
}
