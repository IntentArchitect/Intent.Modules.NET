using System.Diagnostics;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;

namespace Intent.Modules.Common.DriftEngine.Tests.Engine;

/// <summary>
/// The model a design rule compares (guardrails plan, decision 25): a designer's Intent metadata read into packages, elements
/// and associations, now or as it was at the base, the merge-base of HEAD and <c>origin/HEAD</c>.
/// </summary>
public class BaseModelTests
{
    private const string Package = """
        <?xml version="1.0" encoding="utf-8"?>
        <package id="pkg-api" type="Services Package" typeId="df45eaf6-9202-4c25-8dd5-677e9ba1e906">
          <name>Ordering.API</name>
          <stereotypes>
            <stereotype stereotypeDefinitionId="def-published" name="Published Contract">
              <properties>
                <property name="prop-reason" display="Reason" value="Mobile clients call it" />
              </properties>
            </stereotype>
          </stereotypes>
        </package>
        """;

    private const string Folder = """
        <?xml version="1.0" encoding="utf-8"?>
        <class id="folder-orders" type="Folder" typeId="4d95d53a-8855-4f35-aa82-e312643f5c5f">
          <name>Orders</name>
          <parentFolderId>pkg-api</parentFolderId>
        </class>
        """;

    private const string Command = """
        <?xml version="1.0" encoding="utf-8"?>
        <class id="cmd-cancel" type="Command" typeId="ccf14eb6-3a55-4d81-b5b9-d27311c70cb9">
          <name>CancelOrderCommand</name>
          <typeReference id="ref-1">
            <typeId>dto-order</typeId>
            <typeName>OrderDto</typeName>
            <isNullable>true</isNullable>
          </typeReference>
          <parentFolderId>folder-orders</parentFolderId>
          <stereotypes>
            <stereotype stereotypeDefinitionId="def-http" name="Http Settings">
              <properties>
                <property name="prop-verb" display="Verb" value="PUT" />
                <property name="prop-route" display="Route" value="api/orders/cancel" />
              </properties>
            </stereotype>
          </stereotypes>
          <children>
            <element id="field-number" type="DTO-Field" typeId="7baed1fd-469b-4980-8fd9-4cefb8331eb2">
              <name>OrderNumber</name>
              <typeReference id="ref-2">
                <typeId>fb0a362d-e9e2-40de-b6ff-5ce8167cbe74</typeId>
                <typeName>int</typeName>
              </typeReference>
              <parentFolderId>cmd-cancel</parentFolderId>
            </element>
          </children>
        </class>
        """;

    private const string Dto = """
        <?xml version="1.0" encoding="utf-8"?>
        <class id="dto-order" type="DTO" typeId="fee0edca-4aa0-4f77-a524-6bbd84e78734">
          <name>OrderDto</name>
          <parentFolderId>folder-orders</parentFolderId>
          <childElements>
            <element id="field-items" type="DTO-Field" typeId="7baed1fd-469b-4980-8fd9-4cefb8331eb2">
              <name>Items</name>
              <typeReference id="ref-3">
                <typeId>dto-order</typeId>
                <isCollection>true</isCollection>
              </typeReference>
            </element>
          </childElements>
        </class>
        """;

    private const string Handler = """
        <?xml version="1.0" encoding="utf-8"?>
        <class id="handler" type="Integration Event Handler" typeId="c0582230-22f5-4f74-8eb0-ec6fc9364900">
          <name>OrderStartedIntegrationEventHandler</name>
          <parentFolderId>pkg-api</parentFolderId>
          <children>
            <association id="subscription">
              <sourceEnd id="subscription-source" type="Subscribe Integration Event Source End">
                <typeReference id="ref-4"><isNavigable>false</isNavigable></typeReference>
              </sourceEnd>
              <targetEnd id="subscription" type="Subscribe Integration Event Target End">
                <typeReference id="ref-5"><typeId>message-started</typeId></typeReference>
              </targetEnd>
              <associationType>Subscribe Integration Event</associationType>
            </association>
          </children>
        </class>
        """;

    [Fact]
    public void A_designers_metadata_reads_as_packages_elements_and_associations()
    {
        var model = DesignerModel.Read(
        [
            ("Ordering.API/Ordering.API.pkg.config", Package),
            ("Ordering.API/Elements/Folder/Orders__folder.xml", Folder),
            ("Ordering.API/Elements/Command/CancelOrderCommand__cmd.xml", Command),
            ("Ordering.API/Elements/DTO/OrderDto__dto.xml", Dto),
            ("Ordering.API/Elements/Integration Event Handler/Handler__h.xml", Handler)
        ]);

        var package = model.Packages.ShouldHaveSingleItem();
        package.Property("Published Contract", "Reason").ShouldBe("Mobile clients call it");
        var command = model.Find("cmd-cancel").ShouldNotBeNull();
        command.Path.ShouldBe("Ordering.API/Orders/CancelOrderCommand");
        command.Package.ShouldBeSameAs(package);
        command.Property("Http Settings", "Verb").ShouldBe("PUT");
        Shape(command.TypeReference).ShouldBe(("dto-order", "OrderDto", true, false));
        model.TypeOf(command.TypeReference)!.Name.ShouldBe("OrderDto");
        command.Children.ShouldHaveSingleItem().TypeReference!.Name.ShouldBe("int");
        // Older metadata's childElements, and a type named only by id, take the name the model gives it.
        var items = model.Find("field-items").ShouldNotBeNull();
        items.Parent!.Name.ShouldBe("OrderDto");
        Shape(items.TypeReference).ShouldBe(("dto-order", "OrderDto", false, true));
        // An association inline in its source element's children starts from that element.
        model.Associations.ShouldBe([new ModelAssociation("subscription", "Subscribe Integration Event", "handler", "message-started")]);
    }

    [Fact]
    public void The_model_at_the_base_is_the_designers_metadata_at_the_merge_base_whatever_the_workspace_holds()
    {
        var root = Directory.CreateTempSubdirectory("driftengine-model-").FullName;
        try
        {
            Git(root, "init", "-q", "-b", "main");
            Git(root, "config", "user.email", "test@example.com");
            Git(root, "config", "user.name", "Test");
            Write(root, "intent/Ordering/Intent.Metadata/Services/Ordering.API/Ordering.API.pkg.config", Package);
            Write(root, "intent/Ordering/Intent.Metadata/Services/Ordering.API/Elements/Folder/Orders__folder.xml", Folder);
            Write(root, "intent/Ordering/Intent.Metadata/Services/Ordering.API/Elements/Command/CancelOrderCommand__cmd.xml", Command);
            Write(root, "src/Program.cs", "class Program { }");
            Git(root, "add", ".");
            Git(root, "commit", "-q", "-m", "base");
            Git(root, "update-ref", "refs/remotes/origin/main", "HEAD");
            Git(root, "symbolic-ref", "refs/remotes/origin/HEAD", "refs/remotes/origin/main");
            // The command is gone from the workspace; the base still has it.
            File.Delete(Path.Combine(root, "intent/Ordering/Intent.Metadata/Services/Ordering.API/Elements/Command/CancelOrderCommand__cmd.xml"));

            var (found, _) = ChangeBase.Find(Path.Combine(root, "src"), (_, _) => new CodeGraph(), TestContext.Current.CancellationToken,
                Path.Combine(root, "intent", "Ordering", "Intent.Metadata"));
            using var changeBase = found.ShouldNotBeNull();
            changeBase.ModelOf("Services").Find("cmd-cancel")!.Path.ShouldBe("Ordering.API/Orders/CancelOrderCommand");
            changeBase.ModelOf("Domain").Packages.ShouldBeEmpty();
        }
        finally
        {
            foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                File.SetAttributes(file, FileAttributes.Normal);
            }

            Directory.Delete(root, recursive: true);
        }
    }

    private static (string?, string, bool, bool)? Shape(ModelType? type) => type is null ? null : (type.Id, type.Name, type.IsNullable, type.IsCollection);

    private static void Write(string root, string path, string text)
    {
        var file = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    private static void Git(string root, params string[] arguments)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        var error = process.StandardError.ReadToEnd();
        process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        process.ExitCode.ShouldBe(0, $"git {string.Join(" ", arguments)}: {error}");
    }
}
