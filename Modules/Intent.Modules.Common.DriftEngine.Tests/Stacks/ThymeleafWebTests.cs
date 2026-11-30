using System.Text.Json.Nodes;
using Intent.Modules.Common.DriftEngine.Code;
using Intent.Modules.Common.DriftEngine.Extensions;
using Intent.Modules.Common.DriftEngine.Packs;
using Intent.Modules.Common.DriftEngine.Stacks;
using Intent.Modules.Common.DriftEngine.Stacks.Thymeleaf;
using Intent.Modules.Common.DriftEngine.Tests.Harness;

namespace Intent.Modules.Common.DriftEngine.Tests.Stacks;

/// <summary>
/// A Spring Boot app with Thymeleaf views and htmx (a Spring modular monolith's storefront), its User Interface and Services
/// modelled, read by the stock stacks alone: Spring MVC (<c>intent.springmvc</c>, with Spring Security's central
/// <c>authorizeHttpRequests</c> rules) and Thymeleaf (<c>intent.thymeleaf</c>, with the Layout Dialect). The clean run has no
/// finding, and each planted break is one finding of its claim's kind.
/// </summary>
public class ThymeleafWebTests
{
    private const string Templates = "src/main/resources/templates/";

    private static readonly Dictionary<string, string> Code = new()
    {
        [Templates + "layout.html"] = """
            <!DOCTYPE html>
            <html lang="en" xmlns:th="http://www.thymeleaf.org" xmlns:layout="http://www.ultraq.net.nz/thymeleaf/layout"
                  xmlns:sec="http://www.thymeleaf.org/extras/spring-security">
            <head>
                <title>Shop</title>
                <link rel="stylesheet" href="/css/styles.css"/>
            </head>
            <body>
            <nav>
                <a class="brand" th:href="@{/}">Shop</a>
                <a th:href="@{/cart}">Cart</a>
                <a sec:authorize="isAuthenticated()" th:href="@{/logout}">Logout</a>
            </nav>
            <div layout:fragment="content">
                <!-- Your Page Content Here -->
            </div>
            </body>
            </html>
            """,
        [Templates + "products.html"] = """
            <!DOCTYPE html>
            <html lang="en" xmlns:th="http://www.thymeleaf.org" xmlns:layout="http://www.ultraq.net.nz/thymeleaf/layout"
                  layout:decorate="~{layout}">
            <body>
            <div layout:fragment="content">
                <div th:replace="~{partials/products :: products}"> </div>
            </div>
            </body>
            </html>
            """,
        [Templates + "cart.html"] = """
            <!DOCTYPE html>
            <html lang="en" xmlns:th="http://www.thymeleaf.org" xmlns:layout="http://www.ultraq.net.nz/thymeleaf/layout"
                  layout:decorate="~{layout}">
            <body>
            <div layout:fragment="content">
                <div th:insert="~{partials/cart}"></div>
            </div>
            </body>
            </html>
            """,
        [Templates + "order_details.html"] = """
            <!DOCTYPE html>
            <html lang="en" xmlns:th="http://www.thymeleaf.org" xmlns:layout="http://www.ultraq.net.nz/thymeleaf/layout"
                  layout:decorate="~{layout}">
            <head><title>Order &ndash; Shop</title></head>
            <body>
            <div layout:fragment="content">
                <a th:href="${'/products?page=' + 1}">Back</a>
                <span th:text="${order.orderNumber}">n</span>
            </div>
            </body>
            </html>
            """,
        [Templates + "partials/products.html"] = """
            <div id="products" th:fragment="products">
                <div th:replace="~{partials/pagination :: pagination}"></div>
                <form method="post" th:action="@{/buy}">
                    <input type="hidden" name="code" th:value="${product.code}"/>
                </form>
            </div>
            """,
        [Templates + "partials/pagination.html"] = """
            <nav th:fragment="pagination">
                <a href="#" hx-get="${'/products?page='+(productsPage.pageNumber() + 1)}" hx-target="#products">Next</a>
            </nav>
            """,
        [Templates + "partials/cart.html"] = """
            <div id="cart" hx-swap-oob="true">
                <a href="/" class="btn">Continue Shopping</a>
                <form th:action="@{/update-cart}" th:method="post">
                    <input type="number" name="quantity" hx-post="/update-cart" hx-params="code,quantity,_csrf" hx-swap="none"/>
                </form>
            </div>
            """,
        [Templates + "error/404.html"] = """
            <!DOCTYPE html>
            <html lang="en" xmlns:th="http://www.thymeleaf.org"><body><p th:text="${message}">Not found</p></body></html>
            """,
        ["src/main/java/shop/web/ProductWebController.java"] = """
            package shop.web;

            import org.springframework.stereotype.Controller;
            import org.springframework.ui.Model;
            import org.springframework.web.bind.annotation.*;

            @Controller
            class ProductWebController {
                @GetMapping
                String index() {
                    return "redirect:/products";
                }

                @GetMapping("/products")
                String showProducts(@RequestParam(defaultValue = "1") int page, Model model) {
                    if (page < 0) {
                        return "partials/products";
                    }
                    return "products";
                }
            }
            """,
        ["src/main/java/shop/web/CartController.java"] = """
            package shop.web;

            import org.springframework.stereotype.Controller;
            import org.springframework.web.bind.annotation.*;

            @Controller
            class CartController {
                @GetMapping({"/cart"})
                String showCart() {
                    return "cart";
                }

                @PostMapping("/update-cart")
                String updateCart(@RequestParam String code, @RequestParam int quantity) {
                    return "partials/cart";
                }
            }
            """,
        ["src/main/java/shop/web/OrderWebController.java"] = """
            package shop.web;

            import org.springframework.stereotype.Controller;
            import org.springframework.web.bind.annotation.*;

            @Controller
            class OrderWebController {
                @GetMapping("/orders/{orderNumber}")
                String getOrder(@PathVariable String orderNumber) {
                    return "order_details";
                }
            }
            """,
        ["src/main/java/shop/config/WebSecurityConfig.java"] = """
            package shop.config;

            import org.springframework.context.annotation.Bean;
            import org.springframework.context.annotation.Configuration;
            import org.springframework.http.HttpMethod;
            import org.springframework.security.config.annotation.web.builders.HttpSecurity;
            import org.springframework.security.web.SecurityFilterChain;

            @Configuration
            public class WebSecurityConfig {
                private static final String[] PUBLIC_PATHS = { "/", "/login" };

                @Bean
                SecurityFilterChain webSecurityFilterChain(HttpSecurity http) throws Exception {
                    http.authorizeHttpRequests(r -> r.requestMatchers(PUBLIC_PATHS)
                            .permitAll()
                            .requestMatchers(HttpMethod.GET, "/products")
                            .permitAll()
                            .requestMatchers("/buy", "/cart", "/update-cart")
                            .permitAll()
                            .anyRequest()
                            .authenticated());
                    return http.build();
                }
            }
            """
    };

    private static string Model(string productsRoute = "/products", string ordersSecured = """, "Secured": { }""") => $$"""
        { "designers": {
            "Services": { "packages": [{ "id": "services", "name": "Shop.Services", "elements": [
              { "id": "product-controller", "type": "Service", "name": "ProductWebController", "stereotypes": { "Unsecured": { } },
                "children": [
                { "id": "index", "type": "Operation", "name": "index", "typeRef": { "type": "string" },
                  "stereotypes": { "Http Settings": { "Verb": "GET" } } },
                { "id": "show-products", "type": "Operation", "name": "showProducts", "typeRef": { "type": "string" },
                  "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "products" } },
                  "children": [ { "id": "show-products-page", "type": "Parameter", "name": "page", "typeRef": { "type": "int" }, "value": "1",
                    "stereotypes": { "Parameter Settings": { "Source": "From Query" } } } ] } ] },
              { "id": "cart-controller", "type": "Service", "name": "CartController", "stereotypes": { "Unsecured": { } },
                "children": [
                { "id": "show-cart", "type": "Operation", "name": "showCart", "typeRef": { "type": "string" },
                  "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "cart" } } },
                { "id": "update-cart", "type": "Operation", "name": "updateCart", "typeRef": { "type": "string" },
                  "stereotypes": { "Http Settings": { "Verb": "POST", "Route": "update-cart" } },
                  "children": [
                    { "id": "update-cart-code", "type": "Parameter", "name": "code", "typeRef": { "type": "string" },
                      "stereotypes": { "Parameter Settings": { "Source": "From Query" } } },
                    { "id": "update-cart-quantity", "type": "Parameter", "name": "quantity", "typeRef": { "type": "int" },
                      "stereotypes": { "Parameter Settings": { "Source": "From Query" } } } ] } ] },
              { "id": "order-controller", "type": "Service", "name": "OrderWebController", "stereotypes": { "Secured": { } },
                "children": [
                { "id": "get-order", "type": "Operation", "name": "getOrder", "typeRef": { "type": "string" },
                  "stereotypes": { "Http Settings": { "Verb": "GET", "Route": "orders/{orderNumber}" } },
                  "children": [ { "id": "get-order-number", "type": "Parameter", "name": "orderNumber", "typeRef": { "type": "string" },
                    "stereotypes": { "Parameter Settings": { "Source": "From Route" } } } ] } ] } ] }] },
            "User Interface": { "packages": [{ "id": "ui", "name": "Shop.UI", "type": "User Interface Package", "elements": [
              { "id": "layout", "type": "Layout", "name": "layout", "children": [
                { "id": "layout-content", "type": "Region", "name": "content" } ] },
              { "id": "products", "type": "Page", "name": "products", "stereotypes": { "Page": { "Route": "{{productsRoute}}" } },
                "children": [ { "id": "products-page", "type": "Property", "name": "page", "typeRef": { "type": "int", "nullable": true },
                  "stereotypes": { "Query Parameter": { } } } ] },
              { "id": "cart", "type": "Page", "name": "cart", "stereotypes": { "Page": { "Route": "/cart" } } },
              { "id": "order-details", "type": "Page", "name": "order_details",
                "stereotypes": { "Page": { "Route": "/orders/{orderNumber}", "Title": "Order – Shop" }{{ordersSecured}} },
                "children": [ { "id": "order-details-number", "type": "Property", "name": "orderNumber", "typeRef": { "type": "string" },
                  "stereotypes": { "Route Parameter": { } } } ] },
              { "id": "partials", "type": "Folder", "name": "partials", "children": [
                { "id": "partial-products", "type": "Component", "name": "products" },
                { "id": "partial-cart", "type": "Component", "name": "cart" },
                { "id": "partial-pagination", "type": "Component", "name": "pagination" } ] },
              { "id": "error", "type": "Folder", "name": "error", "children": [
                { "id": "not-found", "type": "Page", "name": "404" } ] } ] }],
              "associations": [
                { "id": "layout-to-products", "type": "Composition", "source": { "element": "layout-content" }, "target": { "element": "products" } },
                { "id": "layout-to-cart", "type": "Composition", "source": { "element": "layout-content" }, "target": { "element": "cart" } },
                { "id": "layout-to-order", "type": "Composition", "source": { "element": "layout-content" }, "target": { "element": "order-details" } },
                { "id": "products-uses-partial", "type": "Composition", "source": { "element": "products" }, "target": { "element": "partial-products" } },
                { "id": "partial-uses-pagination", "type": "Composition", "source": { "element": "partial-products" }, "target": { "element": "partial-pagination" } },
                { "id": "cart-uses-partial", "type": "Composition", "source": { "element": "cart" }, "target": { "element": "partial-cart" } },
                { "id": "layout-nav-products", "type": "Navigation", "source": { "element": "layout" }, "target": { "element": "products" } },
                { "id": "layout-nav-cart", "type": "Navigation", "source": { "element": "layout" }, "target": { "element": "cart" } },
                { "id": "partial-cart-nav-products", "type": "Navigation", "source": { "element": "partial-cart" }, "target": { "element": "products" } },
                { "id": "order-nav-products", "type": "Navigation", "source": { "element": "order-details" }, "target": { "element": "products" } },
                { "id": "partial-cart-calls-update", "type": "Call Service Operation Action", "source": { "element": "partial-cart" }, "target": { "element": "update-cart" } },
                { "id": "pagination-calls-show", "type": "Call Service Operation Action", "source": { "element": "partial-pagination" }, "target": { "element": "show-products" } } ] },
            "Codebase Structure": { "packages": [{ "id": "root", "name": "Shop", "type": "Root Folder",
              "stereotypes": { "Drift Scope": { "Entries": [ { "Glob": "src/**", "Scope": "In" } ] } } }] } } }
        """;

    [Fact]
    public void The_app_the_model_states_is_clean_with_the_stock_stacks()
    {
        var result = Run(Code);

        Errors(result).ShouldBeEmpty(Describe(result));
        result.Findings.ShouldNotContain(x => x.Rule == "scope/unread", Describe(result));
        foreach (var (element, kind) in new[]
                 {
                     ("layout", "type.exists"), ("partial-products", "type.exists"), ("not-found", "type.exists"),
                     ("layout", "component.kind"), ("products", "component.kind"), ("partial-cart", "component.kind"),
                     ("products", "page.route"), ("order-details", "page.route"), ("order-details", "page.title"),
                     ("layout-content", "region.outlet"), ("products-page", "property.query"), ("order-details-number", "property.route"),
                     ("products-page", "member.type"), ("cart", "security"), ("order-details", "security"),
                     ("show-products", "security"), ("get-order", "security"), ("update-cart", "security")
                 })
        {
            Claim(result, element, kind).Outcome.ShouldBe("verified", $"{element} {kind}\n{Describe(result)}");
        }

        foreach (var (link, kind) in new[]
                 {
                     ("layout-to-products", "intent.uses"), ("products-uses-partial", "intent.uses"), ("partial-uses-pagination", "intent.uses"), ("cart-uses-partial", "intent.uses"),
                     ("layout-nav-products", "intent.navigates"), ("layout-nav-cart", "intent.navigates"), ("partial-cart-nav-products", "intent.navigates"), ("order-nav-products", "intent.navigates"),
                     ("partial-cart-calls-update", "intent.invokes"), ("pagination-calls-show", "intent.invokes")
                 })
        {
            result.Claims.Where(x => x.Kind == kind && x.Element == link).ShouldAllBe(x => x.Outcome == "verified", $"{link} {kind}\n{Describe(result)}");
            result.Claims.Count(x => x.Kind == kind && x.Element == link).ShouldBeGreaterThan(0, $"{link} {kind}\n{Describe(result)}");
        }
    }

    [Theory]
    [InlineData("partials/cart.html", " hx-post=\"/update-cart\"", "", "claim/intent.invokes")]
    [InlineData("products.html", "<div th:replace=\"~{partials/products :: products}\"> </div>", "", "claim/intent.uses")]
    [InlineData("products.html", "layout:decorate=\"~{layout}\"", "", "claim/intent.uses")]
    [InlineData("layout.html", "<a th:href=\"@{/cart}\">Cart</a>", "", "claim/intent.navigates")]
    [InlineData("layout.html", "layout:fragment=\"content\"", "layout:fragment=\"main\"", "claim/region.outlet")]
    [InlineData("order_details.html", "<title>Order &ndash; Shop</title>", "<title>Order</title>", "claim/page.title")]
    [InlineData("partials/pagination.html", "hx-get=", "hx-post=", "claim/intent.invokes")]
    public void A_planted_break_in_a_template_is_one_finding_of_its_kind(string file, string from, string to, string rule)
    {
        var code = new Dictionary<string, string>(Code);
        if (file == "partials/cart.html")
        {
            code[Templates + file] = code[Templates + file].Replace(" th:action=\"@{/update-cart}\"", "");
        }

        code[Templates + file].IndexOf(from, StringComparison.Ordinal).ShouldBeGreaterThanOrEqualTo(0);
        code[Templates + file] = code[Templates + file].Replace(from, to);

        var result = Run(code);

        var errors = Errors(result);
        errors.Count.ShouldBe(1, Describe(result));
        errors[0].Rule.ShouldBe(rule, Describe(result));
    }

    [Fact]
    public void A_template_a_page_names_that_isnt_there_is_reported()
    {
        var code = new Dictionary<string, string>(Code);
        code.Remove(Templates + "order_details.html");

        var result = Run(code);

        var errors = Errors(result);
        errors.Count.ShouldBe(1, Describe(result));
        errors[0].Rule.ShouldBe("claim/type.exists", Describe(result));
        errors[0].Subject.Element.ShouldBe("order-details");
    }

    [Fact]
    public void A_page_route_the_code_doesnt_serve_is_reported()
    {
        var result = Run(Code, Model(productsRoute: "/catalog"));

        var errors = Errors(result);
        errors.Count.ShouldBe(1, Describe(result));
        errors[0].Rule.ShouldBe("claim/page.route", Describe(result));
    }

    [Fact]
    public void A_page_the_central_rules_secure_is_reported_when_the_model_leaves_it_open()
    {
        var result = Run(Code, Model(ordersSecured: ""));

        var errors = Errors(result);
        errors.Count.ShouldBe(1, Describe(result));
        errors[0].Rule.ShouldBe("claim/security", Describe(result));
        errors[0].Subject.Element.ShouldBe("order-details");
    }

    [Fact]
    public void A_page_the_rules_open_to_anyone_is_reported_when_the_model_secures_it()
    {
        var code = new Dictionary<string, string>(Code);
        var config = "src/main/java/shop/config/WebSecurityConfig.java";
        code[config] = code[config].Replace("{ \"/\", \"/login\" }", "{ \"/\", \"/login\", \"/orders/**\" }");

        var result = Run(code);

        // The Service's handler and the page it renders both state Secured, and the code opens both.
        var errors = Errors(result);
        string.Join(", ", errors.Select(x => x.Subject.Element).Order(StringComparer.Ordinal)).ShouldBe("get-order, order-details", Describe(result));
        errors.ShouldAllBe(x => x.Rule == "claim/security");
    }

    [Fact]
    public void A_partial_a_handler_also_renders_for_htmx_states_no_page_route()
    {
        var result = Run(Code);

        result.Claims.ShouldNotContain(x => x.Kind == "page.route" && x.Element == "partial-products");
        Claim(result, "partial-products", "component.kind").Outcome.ShouldBe("verified");
    }

    [Fact]
    public void Templates_are_claimed_by_the_views_the_code_renders_and_their_folder()
    {
        var root = Write(Code);
        try
        {
            var graph = new CodeGraph();
            var java = StockExtensions.All.SelectMany(x => x.Languages).Single(x => x.Name == "java");
            java.Read(root, Code.Keys.Where(x => x.EndsWith(".java", StringComparison.Ordinal)).ToList(), graph, TestContext.Current.CancellationToken);
            foreach (var reader in StockExtensions.Find("intent.springmvc")!.Readers)
            {
                reader.Read(graph);
            }

            var thymeleaf = (IClaimingLanguage)new ThymeleafExtension().Languages.Single();
            var claims = thymeleaf.Claim(root, Code.Keys.Where(thymeleaf.MayClaim).ToList(), graph).ToDictionary(x => x.Path, x => x.Evidence);

            claims[Templates + "products.html"].ShouldBe(ClaimEvidence.Named);
            claims[Templates + "layout.html"].ShouldBe(ClaimEvidence.Named);
            claims[Templates + "partials/pagination.html"].ShouldBe(ClaimEvidence.Named);
            claims[Templates + "error/404.html"].ShouldBe(ClaimEvidence.Folder);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData("""<a th:href="@{/orders/{n}(n=${order.orderNumber})}">Order</a>""")]
    [InlineData("""<a th:href="${'/orders/' + order.orderNumber}">Order</a>""")]
    [InlineData("""<a th:href="|/orders/${order.orderNumber}|">Order</a>""")]
    [InlineData("""<a href="#" data-th-href="@{/orders/{n}(n=${order.orderNumber})}">Order</a>""")]
    public void A_link_expression_naming_a_route_with_a_value_navigates_to_its_page(string link)
    {
        var code = new Dictionary<string, string>(Code);
        code[Templates + "cart.html"] = code[Templates + "cart.html"].Replace("<div th:insert=\"~{partials/cart}\"></div>", "<div th:insert=\"~{partials/cart}\"></div>\n    " + link);
        const string anchor = """{ "id": "order-nav-products",""";
        const string added = """{ "id": "cart-nav-order", "type": "Navigation", "source": { "element": "cart" }, "target": { "element": "order-details" } }, """;
        var model = Model().Replace(anchor, added + anchor);

        var result = Run(code, model);

        Errors(result).ShouldBeEmpty(Describe(result));
        result.Claims.Single(x => x.Kind == "intent.navigates" && x.Element == "cart-nav-order").Outcome.ShouldBe("verified", Describe(result));
    }

    // ------------------------------------------------------------------ harness

    private static List<Finding> Errors(RunResult result) => result.Findings.Where(x => x.Severity is "error" or "warning").ToList();

    private static Claim Claim(RunResult result, string element, string kind) => result.Claims.Single(x => x.Element == element && x.Kind == kind);

    private static string Describe(RunResult result) =>
        "\nClaims:\n" + string.Join("\n", result.Claims.Where(x => x.Outcome != "verified").Select(x => $"  {x.Kind} {x.Element} expected={x.Expected} -> {x.Outcome} {x.Reason} {x.Reading?.Value} {x.Reading?.At?.File}:{x.Reading?.At?.Line} {x.Reading?.Detail}"))
        + "\nFindings:\n" + string.Join("\n", result.Findings.Select(x => $"  {x.Rule} [{x.Severity}] {x.Subject.File}:{x.Subject.Line} {x.Subject.Element} {x.Message}"));

    private static string Write(IReadOnlyDictionary<string, string> code)
    {
        var root = Directory.CreateTempSubdirectory("driftengine-thymeleaf-").FullName;
        foreach (var (path, source) in code)
        {
            var full = Path.Combine(root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, source);
        }

        return root;
    }

    private static RunResult Run(IReadOnlyDictionary<string, string> code, string? model = null)
    {
        var root = Write(code);
        try
        {
            var designers = FixtureModel.Build(JsonNode.Parse(model ?? Model())!, out var references);
            var packs = new[] { "intent.core", "intent.services", "intent.ui" }.Select(x => Pack.Stock(x)!).ToList();
            return DriftEngine.Run(new DriftInput(designers, root, packs, StockExtensions.All) { References = references });
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
