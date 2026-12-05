using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Stacks.Ecosystems;

namespace Intent.Modules.Common.DriftEngine.Tests.Stacks;

/// <summary>
/// The ecosystems' package files (<see cref="IPackageFiles"/>): what each declares it builds with, packages and projects,
/// where it is written (<see cref="CodeGraph.Dependencies"/>), the rules about packages read. Only direct dependencies:
/// tools, build plugins and lock files aren't read.
/// </summary>
public class PackageFilesTests
{
    [Fact]
    public void NuGet_reads_project_files_Directory_Build_files_global_references_and_packages_config()
    {
        var graph = Read(new NuGetPackages(),
            ("Directory.Packages.props", """
                <Project>
                  <ItemGroup>
                    <PackageVersion Include="MediatR" Version="12.2.0" />
                    <GlobalPackageReference Include="Nerdbank.GitVersioning" Version="3.6.0" />
                  </ItemGroup>
                </Project>
                """),
            ("Directory.Build.props", """
                <Project>
                  <ItemGroup>
                    <PackageReference Include="StyleCop.Analyzers" Version="1.1.118" />
                  </ItemGroup>
                </Project>
                """),
            ("src/Api/Shop.Api.csproj", """
                <Project Sdk="Microsoft.NET.Sdk.Web">
                  <ItemGroup>
                    <PackageReference Include="MediatR" />
                    <PackageReference Include="Serilog">
                      <Version>4.0.0</Version>
                    </PackageReference>
                    <PackageReference Include="Polly" VersionOverride="8.0.0" />
                    <PackageReference Update="Serilog" Version="4.1.0" />
                    <ProjectReference Include="..\Domain\Shop.Domain.csproj" />
                  </ItemGroup>
                </Project>
                """),
            ("legacy/packages.config", """
                <?xml version="1.0" encoding="utf-8"?>
                <packages>
                  <package id="Newtonsoft.Json" version="13.0.3" targetFramework="net48" />
                </packages>
                """));

        graph.Dependencies["Directory.Packages.props"].ShouldBe([Package("Nerdbank.GitVersioning", "3.6.0", "Directory.Packages.props", 4)]);
        graph.Dependencies["Directory.Build.props"].ShouldBe([Package("StyleCop.Analyzers", "1.1.118", "Directory.Build.props", 3)]);
        graph.Dependencies["src/Api/Shop.Api.csproj"].ShouldBe(
        [
            Package("MediatR", "12.2.0", "src/Api/Shop.Api.csproj", 3),
            Package("Serilog", "4.0.0", "src/Api/Shop.Api.csproj", 4),
            Package("Polly", "8.0.0", "src/Api/Shop.Api.csproj", 7),
            new DependencyNode("project", "src/Domain/Shop.Domain.csproj", null, new Span("src/Api/Shop.Api.csproj", 9))
        ]);
        graph.Dependencies["legacy/packages.config"].ShouldBe([Package("Newtonsoft.Json", "13.0.3", "legacy/packages.config", 3)]);
    }

    [Fact]
    public void Npm_reads_every_dependency_section_and_names_local_projects_as_projects()
    {
        var graph = Read(new NpmPackages(),
            ("package.json", """
                { "name": "shop", "private": true, "workspaces": ["apps/*", "libs/*"], "devDependencies": { "typescript": "~5.4.0" } }
                """),
            ("apps/web/package.json", """
                {
                  "name": "@shop/web",
                  "scripts": { "build": "ng build" },
                  "dependencies": {
                    "@angular/core": "^17.3.0",
                    "@shop/ui": "workspace:*",
                    "@shop/core": "^1.0.0",
                    "legacy": "file:../../vendor/legacy",
                    "lodash": "npm:lodash-es@^4.17.21"
                  },
                  "peerDependencies": { "rxjs": "^7.8.0" },
                  "optionalDependencies": { "fsevents": "2.3.3" },
                  "overrides": { "semver": "7.6.0" }
                }
                """),
            ("libs/ui/package.json", """{ "name": "@shop/ui" }"""),
            ("libs/core/package.json", """{ "name": "@shop/core", "dependencies": {} }"""));

        graph.Dependencies["package.json"].ShouldBe([Package("typescript", "~5.4.0", "package.json", 1)]);
        graph.Dependencies["apps/web/package.json"].ShouldBe(
        [
            Package("@angular/core", "^17.3.0", "apps/web/package.json", 5),
            Project("libs/ui/package.json", "apps/web/package.json", 6),
            Project("libs/core/package.json", "apps/web/package.json", 7),
            Project("vendor/legacy/package.json", "apps/web/package.json", 8),
            Package("lodash-es", "^4.17.21", "apps/web/package.json", 9),
            Package("rxjs", "^7.8.0", "apps/web/package.json", 11),
            Package("fsevents", "2.3.3", "apps/web/package.json", 12)
        ]);
        graph.Dependencies["libs/core/package.json"].ShouldBeEmpty();
    }

    [Fact]
    public void Maven_reads_dependencies_with_their_resolved_versions_and_sibling_modules_as_projects()
    {
        var graph = Read(new MavenPackages(),
            ("pom.xml", """
                <project xmlns="http://maven.apache.org/POM/4.0.0">
                  <groupId>com.shop</groupId>
                  <artifactId>shop-parent</artifactId>
                  <version>1.2.0</version>
                  <properties><jackson.version>2.17.0</jackson.version></properties>
                  <dependencyManagement>
                    <dependencies>
                      <dependency><groupId>org.slf4j</groupId><artifactId>slf4j-api</artifactId><version>2.0.12</version></dependency>
                      <dependency><groupId>org.springframework.boot</groupId><artifactId>spring-boot-dependencies</artifactId><version>3.2.4</version><type>pom</type><scope>import</scope></dependency>
                    </dependencies>
                  </dependencyManagement>
                </project>
                """),
            ("core/pom.xml", """
                <project xmlns="http://maven.apache.org/POM/4.0.0">
                  <parent><groupId>com.shop</groupId><artifactId>shop-parent</artifactId><version>1.2.0</version></parent>
                  <artifactId>shop-core</artifactId>
                </project>
                """),
            ("api/pom.xml", """
                <project xmlns="http://maven.apache.org/POM/4.0.0">
                  <parent><groupId>com.shop</groupId><artifactId>shop-parent</artifactId><version>1.2.0</version></parent>
                  <artifactId>shop-api</artifactId>
                  <dependencies>
                    <dependency><groupId>com.fasterxml.jackson.core</groupId><artifactId>jackson-databind</artifactId><version>${jackson.version}</version></dependency>
                    <dependency><groupId>org.slf4j</groupId><artifactId>slf4j-api</artifactId></dependency>
                    <dependency><groupId>${project.groupId}</groupId><artifactId>shop-core</artifactId><version>${project.version}</version></dependency>
                  </dependencies>
                  <profiles><profile><dependencies>
                    <dependency><groupId>junit</groupId><artifactId>junit</artifactId><version>4.13.2</version><scope>test</scope></dependency>
                  </dependencies></profile></profiles>
                  <build><plugins><plugin><groupId>org.apache.maven.plugins</groupId><artifactId>maven-compiler-plugin</artifactId></plugin></plugins></build>
                </project>
                """));

        graph.Dependencies["pom.xml"].ShouldBe([Package("org.springframework.boot:spring-boot-dependencies", "3.2.4", "pom.xml", 9)]);
        graph.Dependencies["api/pom.xml"].ShouldBe(
        [
            Package("com.fasterxml.jackson.core:jackson-databind", "2.17.0", "api/pom.xml", 5),
            Package("org.slf4j:slf4j-api", "2.0.12", "api/pom.xml", 6),
            Project("core/pom.xml", "api/pom.xml", 7),
            Package("junit:junit", "4.13.2", "api/pom.xml", 10)
        ]);
    }

    [Fact]
    public void Gradle_reads_coordinates_named_parts_catalog_libraries_and_projects_but_not_plugins_or_constraints()
    {
        var graph = Read(new GradlePackages(),
            ("settings.gradle", "include 'core', 'api'"),
            ("gradle/libs.versions.toml", """
                [versions]
                spring = "6.1.5"

                [libraries]
                spring-web = { module = "org.springframework:spring-web", version.ref = "spring" }
                jackson = "com.fasterxml.jackson.core:jackson-databind:2.17.0"
                okhttp = { group = "com.squareup.okhttp3", name = "okhttp", version = "4.12.0" }

                [bundles]
                web = ["spring-web", "jackson"]
                """),
            ("core/build.gradle", "plugins { id 'java' }\n"),
            ("api/build.gradle", """
                buildscript {
                    dependencies { classpath 'com.github.node-gradle:gradle-node-plugin:7.0.2' }
                }
                plugins { id 'org.springframework.boot' version '3.2.4' }
                dependencies {
                    implementation 'org.apache.commons:commons-lang3:3.14.0'
                    implementation group: 'com.google.guava', name: 'guava', version: '33.1.0-jre'
                    implementation project(':core')
                    implementation libs.spring.web
                    implementation libs.bundles.web
                    implementation(platform('org.springframework.boot:spring-boot-dependencies:3.2.4'))
                    implementation files('lib/local.jar')
                    testImplementation('junit:junit:4.13.2') {
                        exclude group: 'org.hamcrest', module: 'hamcrest-core'
                    }
                    constraints {
                        implementation 'org.yaml:snakeyaml:2.2'
                    }
                }
                """),
            ("tools/build.gradle.kts", """
                dependencies {
                    implementation(libs.okhttp)
                    testImplementation(kotlin("test"))
                    implementation(group = "io.ktor", name = "ktor-client-core", version = "2.3.9")
                }
                """));

        graph.Dependencies["core/build.gradle"].ShouldBeEmpty();
        graph.Dependencies["api/build.gradle"].ShouldBe(
        [
            Package("org.apache.commons:commons-lang3", "3.14.0", "api/build.gradle", 6),
            Package("com.google.guava:guava", "33.1.0-jre", "api/build.gradle", 7),
            Project("core/build.gradle", "api/build.gradle", 8),
            Package("org.springframework:spring-web", "6.1.5", "api/build.gradle", 9),
            Package("org.springframework:spring-web", "6.1.5", "api/build.gradle", 10),
            Package("com.fasterxml.jackson.core:jackson-databind", "2.17.0", "api/build.gradle", 10),
            Package("org.springframework.boot:spring-boot-dependencies", "3.2.4", "api/build.gradle", 11),
            Package("junit:junit", "4.13.2", "api/build.gradle", 13)
        ]);
        graph.Dependencies["tools/build.gradle.kts"].ShouldBe(
        [
            Package("com.squareup.okhttp3:okhttp", "4.12.0", "tools/build.gradle.kts", 2),
            Package("org.jetbrains.kotlin:kotlin-test", null, "tools/build.gradle.kts", 3),
            Package("io.ktor:ktor-client-core", "2.3.9", "tools/build.gradle.kts", 4)
        ]);
    }

    [Fact]
    public void Python_reads_requirements_files_and_their_includes_pyproject_Pipfile_and_setup_cfg()
    {
        var graph = Read(new PythonPackages(),
            ("requirements.txt", """
                # The service's requirements
                -r common.txt
                --index-url https://pypi.org/simple
                Django[argon2]>=5.0,<6 ; python_version >= "3.10"
                requests==2.31.0 \
                    --hash=sha256:58cd2187c01e70e6e26505bca751777aa9f2ee0b7f4300988b709f44e013003f
                -e ./libs/core
                pkg @ https://example.com/pkg-1.0.tar.gz
                git+https://github.com/shop/tool.git
                """),
            ("common.txt", "attrs==23.2.0\n"),
            ("libs/core/pyproject.toml", """
                [build-system]
                requires = ["hatchling"]

                [project]
                name = "shop-core"
                dependencies = [
                  "pydantic>=2.6",
                  "shop-utils",
                ]

                [project.optional-dependencies]
                redis = ["redis>=5"]

                [dependency-groups]
                dev = ["pytest>=8", { include-group = "lint" }]

                [tool.uv.sources]
                shop-utils = { workspace = true }
                """),
            ("apps/api/pyproject.toml", """
                [tool.poetry.dependencies]
                python = "^3.11"
                fastapi = "^0.110.0"
                shop-core = { path = "../../libs/core", develop = true }

                [tool.poetry.group.dev.dependencies]
                mypy = { version = "^1.9", optional = true }
                """),
            ("apps/worker/Pipfile", """
                [packages]
                celery = "*"

                [dev-packages]
                black = ">=24.0"
                """),
            ("apps/legacy/setup.cfg", """
                [metadata]
                name = legacy

                [options]
                install_requires =
                    six>=1.16
                    click

                [options.extras_require]
                docs = sphinx>=7
                """));

        graph.Dependencies["requirements.txt"].ShouldBe(
        [
            Package("Django", ">=5.0,<6", "requirements.txt", 4),
            Package("requests", "==2.31.0", "requirements.txt", 5),
            Project("libs/core/pyproject.toml", "requirements.txt", 7),
            Package("pkg", null, "requirements.txt", 8)
        ]);
        graph.Dependencies["common.txt"].ShouldBe([Package("attrs", "==23.2.0", "common.txt", 1)]);
        graph.Dependencies["libs/core/pyproject.toml"].ShouldBe(
        [
            Package("pydantic", ">=2.6", "libs/core/pyproject.toml", 7),
            Project("shop-utils", "libs/core/pyproject.toml", 8),
            Package("redis", ">=5", "libs/core/pyproject.toml", 12),
            Package("pytest", ">=8", "libs/core/pyproject.toml", 15)
        ]);
        graph.Dependencies["apps/api/pyproject.toml"].ShouldBe(
        [
            Package("fastapi", "^0.110.0", "apps/api/pyproject.toml", 3),
            Project("libs/core/pyproject.toml", "apps/api/pyproject.toml", 4),
            Package("mypy", "^1.9", "apps/api/pyproject.toml", 7)
        ]);
        graph.Dependencies["apps/worker/Pipfile"].ShouldBe(
        [
            Package("celery", null, "apps/worker/Pipfile", 2),
            Package("black", ">=24.0", "apps/worker/Pipfile", 5)
        ]);
        graph.Dependencies["apps/legacy/setup.cfg"].ShouldBe(
        [
            Package("six", ">=1.16", "apps/legacy/setup.cfg", 6),
            Package("click", null, "apps/legacy/setup.cfg", 7),
            Package("sphinx", ">=7", "apps/legacy/setup.cfg", 10)
        ]);
    }

    [Fact]
    public void A_package_file_that_wont_parse_is_a_failure_not_an_empty_list()
    {
        var graph = Read(new NpmPackages(), ("package.json", """{ "dependencies": { "a": "1" """));
        graph.Dependencies.ShouldNotContainKey("package.json");
        graph.Failures.ShouldContain(x => x.File == "package.json");
    }

    private static DependencyNode Package(string name, string? version, string file, int line) => new("package", name, version, new Span(file, line));

    private static DependencyNode Project(string name, string file, int line) => new("project", name, null, new Span(file, line));

    /// <summary>The files written to a temporary folder, and the ones the ecosystem reads read.</summary>
    private static CodeGraph Read(IPackageFiles packages, params (string Path, string Text)[] files)
    {
        var root = Directory.CreateTempSubdirectory("driftengine-packages-").FullName;
        try
        {
            foreach (var (path, text) in files)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root, path))!);
                File.WriteAllText(Path.Combine(root, path), text);
            }

            var graph = new CodeGraph();
            packages.Read(root, files.Select(x => x.Path).Where(packages.Reads).ToList(), graph);
            return graph;
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
