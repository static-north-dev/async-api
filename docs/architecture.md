# ADR 0001 — AsyncAPI document generation and export

Accepted through M6.

## Packages and compatibility

`StaticNorth.AsyncApi.Core` owns the document model and JSON codec. `StaticNorth.AsyncApi.Generator` and `StaticNorth.AsyncApi.Client` each depend on Core for their `net11.0` runtime libraries.

The Generator project also builds a `netstandard2.0` target for compiler hosts. That target contains the producer and client incremental generators and ships as `StaticNorth.AsyncApi.Generator.Analyzers.dll` under `analyzers/dotnet/cs` in the Generator package. Client depends on the Generator package for its analyzer asset. An application referencing both packages resolves the same analyzer once. The analyzer target has private compiler references and loads independently of the runtime libraries.

The first wire format is AsyncAPI 3.1.0 JSON. Its version is independent of both the package version and the API's `info.version`. Core models document sections independently of producer builders and client generation. The builder constructs the typed graph directly. The JSON reader accepts exactly 3.1.0 and checks basic document structure and modeled value types. Bindings expose protocol names, declared versions, and reference targets. Schema slots expose references and the declared format of multi-format schemas. The codec preserves open-ended schema bodies, protocol-specific settings, and additional fields as JSON. The writer orders object properties by ordinal name, keeps array order and preserves numeric token spelling.

Existing callers can replace `Root` and section JSON traversal with typed properties such as `document.Channels?["orders"].Address`. `AdditionalFields` exposes extensions and unknown fields on each modeled object. Referenceable slots expose `Reference`, and relationships that require a reference expose `AsyncApiReference.Target`. Both retain the original URI fragment or external target. Absent maps and objects are null. An omitted list is a default `ImmutableArray<T>`, distinguishable from an explicitly empty list with `IsDefault`. Use `AsyncApiJson.Write` to obtain the complete wire document. Producer inference emits AsyncAPI Schema Objects, with explicit schema overrides for advanced contracts.

Message examples expose C# values on `Payload` and `Headers`. JSON objects become read-only dictionaries, arrays become immutable arrays, and scalars become C# values. `HasPayload` distinguishes an omitted payload from an explicit null. The example retains its wire snapshot so exporting preserves numbers exactly, including values beyond CLR numeric ranges. Assigning a new example value captures its serialized shape before the caller can mutate it.

The [AsyncAPI 3.1.0 specification](https://www.asyncapi.com/docs/reference/specification/v3.1.0) and [tooling release notes](https://www.asyncapi.com/blog/release-notes-3.1.0) govern compatibility. Compatibility tests use the official JavaScript parser pinned to 3.6.6 with `@asyncapi/specs` 6.11.1. Node is used for contract preparation and compatibility tests.

## Producer API for M2

Types in `StaticNorth.AsyncApi.Generator` expose these entry points.

| Entry point | Contract |
| --- | --- |
| `[AsyncApiDefinition]` | Marks a class for discovery in the current C# compilation. |
| `IAsyncApiMessageDefinition<TMessage>.Configure(IMessageBuilder<TMessage>)` | Declares message metadata and the payload schema. |
| `IAsyncApiChannelDefinition.Configure(IChannelBuilder)` | Declares a channel ID, address and channel metadata. |
| `IAsyncApiOperationDefinition.Configure(IOperationBuilder)` | Declares an operation ID, channel ID, action and message references. |
| `AsyncApiDocumentBuilder(Action<IDocumentBuilder> configure, JsonSerializerOptions? serializerOptions = null)` | Configures root metadata and optionally uses a copy of the application's serializer options. |
| `AddMessage<TMessage>(Func<IAsyncApiMessageDefinition<TMessage>> create)`, `AddChannel(Func<IAsyncApiChannelDefinition> create)`, `AddOperation(Func<IAsyncApiOperationDefinition> create)` | Registers explicit factories on the document builder. Each method returns the builder. |
| `AsyncApiDocumentBuilder.Build()` | Executes root and definition configuration, validates the resulting graph and returns a Core `AsyncApiDocument`. |
| `AsyncApiJson.Write(AsyncApiDocument)` | Serializes the document as UTF-8 JSON. |

Roslyn emits an internal `StaticNorth.AsyncApi.Generated.AsyncApiDefinitions` type when a compilation has at least one valid marked definition. Its `public static void Register(AsyncApiDocumentBuilder builder)` method registers accessible, concrete classes through strongly typed factories in fully qualified name order. Each marked class implements exactly one definition interface and has an accessible parameterless constructor. Register definitions requiring services explicitly with factories at the application's composition root. Factories run once per registration on each `Build()` and the caller owns the lifetime of any objects it supplies. A host can cache a successful snapshot and rebuild when its configuration changes. Configuration should be deterministic and side-effect free.

Roslyn validates declarations such as inaccessible types, unsupported generic shapes and a conflicting generated entry point. The builder validates configured IDs, required metadata and builder-authored references when it executes `Configure`. A message component ID defaults to its name and can be set with `Id(...)`. Multiple definitions can use the same CLR payload type. Each channel selects messages by component ID and may assign its own local keys. Operations select messages using those channel keys.

`SNA1001` reports invalid definition classes and `SNA1002` reports a conflicting generated registration name.

Schema inference uses the .NET JSON Schema exporter. Defaults use camel case and respect nullable annotations and required constructor parameters. An explicit serializer configuration controls the same wire shape for inferred schemas and examples. Recursive schemas refer back into the message's reusable schema component. Supply explicit schemas for opaque types, custom converters, polymorphism or reference handling.

## Output and hosting

An application can write `AsyncApiJson.Write(builder.Build())` to a file or stream. An explicit export command in the compiled host calls that same API in a separate process. Compilation performs discovery and registration generation only. An explicit export host is sufficient for M2. A reusable CLI remains a later developer experience decision.

Setting `AsyncApiEnableAspNetCore` in a host project compiles the Generator package's endpoint extensions into that host. `AddAsyncApi` registers a scoped builder factory. `MapAsyncApi` maps `/asyncapi.json` by default and returns the native endpoint convention builder for host authorization and other metadata. Each request builds a fresh document and reports document configuration errors as a generic 500 problem response. `MapAsyncApiSnapshot` serves pre-serialized bytes for a shared contract. The host calls `Update` to publish a new snapshot after successful serialization. In-flight responses can finish with the previous version. Both routes disable client caching and support the same authorization policies.

### Optional documentation viewer

The web sample uses the official [AsyncAPI React 3.2.3 standalone bundle](https://github.com/asyncapi/asyncapi-react/releases/tag/v3.2.3). It is Apache-2.0 and ships with React and the AsyncAPI parser. Chromium renders the generated AsyncAPI 3.1.0 Orders document, including its operation, message and payload example. The [AsyncAPI HTML template](https://github.com/asyncapi/html-template) also uses this component and is suited to prebuilt documentation snapshots. The standalone bundle lets the browser read the live contract directly from the host's authorized endpoint.

The shipped JavaScript and stylesheet total about 2.93 MiB minified or 636 KiB when gzipped. These are file measurements. Actual transfer size depends on response compression. The sample embeds those assets, its viewer files, the upstream license and the bundle's third-party notices only when built with `AsyncApiEnableViewer=true`. Node and React stay in the sample tooling. The three NuGet projects build independently of the viewer.

The public viewer shell contains the named JSON endpoint's path and loads its scripts locally. The browser uses same-origin requests, rejects redirects and asks for the sample bearer token on a `401` in a secure context such as HTTPS or loopback. ASP.NET Core continues to authorize the document. The renderer's Ajv validator compiles schemas at runtime and requires `unsafe-eval` in the viewer page's Content Security Policy. The page limits script and network sources to the host's origin, and its styles permit inline declarations used by the component. The sample renders producer-generated documents with local references.

## Consumer boundary

The Client generator reads local `*.asyncapi.json` documents from `AdditionalFiles`. The Generator project's compiler target runs in the .NET 11 SDK host and uses its `System.Text.Json` runtime. The Client package exposes compiler-visible metadata for per-file settings. It supplies the same analyzer as the Generator package, and the analyzer loads once when both packages are present.

The standalone [bundler](../tools/bundle-contract/cli.mjs) prepares YAML and JSON contracts before compilation. It keeps named root and component slots and stores other referenced definitions under the reserved `x-staticnorth-bundled` extension. It uses JSON Pointers and file-relative resolution, with no network access or JSON Schema `$id` and anchor resolution. Bundling leaves examples, extensions, and non-AsyncAPI schema bodies as data. Compatibility tests run the official parser on both the split fixture's bundle and its single-file equivalent, then compile both with the packed client analyzer and compare the emitted source bytes.

A documented `send` produces a subscriber contract with a `ValueTask<IAsyncDisposable>` subscription handle. A documented `receive` produces a publisher contract with a `ValueTask` method. Each method takes an optional cancellation token. Operation metadata preserves the original AsyncAPI routing keys and binding JSON. When Client is referenced, the generator also emits concrete implementations that delegate to the supplied transport.

`SpecificationFetcher` runs in an explicit host before compilation. Refresh downloads up to 4 MiB, checks structure and any supplied checksum, and replaces the local file after validation. The authentication provider can set request headers for the original HTTPS destination. Redirects fail the refresh. Offline mode verifies the local file against a required SHA-256 checksum. Refresh always requests a fresh response. Conditional requests and automatic cache fallback are deferred.

`SNA2001` identifies invalid documents, `SNA2002` identifies unsupported constructs, and `SNA2003` identifies conflicts between generated or existing symbols. Diagnostics identify the input file and include the relevant JSON path for contract errors.

## Transport boundary

`IAsyncApiTransport` in Core publishes envelopes and returns an async disposable handle for subscriptions. Both operations carry an `AsyncApiMessageRoute` with a concrete channel address, channel-local message key, operation ID, content type, and optional binding JSON. Envelope construction snapshots payload bytes and headers. Adapters and handlers treat the envelope as read-only. The generated typed interfaces expose the payload and cancellation token. Code that needs headers or correlation IDs can use the envelope API directly.

Generated clients serialize and deserialize JSON using a copy of the supplied serializer options. They compare media types case-insensitively and ignore media type parameters. A malformed payload, mismatched media type, or unexpected null fails delivery before the typed handler runs. A message without a payload uses zero bytes. The caller supplies the concrete address for templates and unspecified addresses.

The in-memory adapter routes by ordinal channel address and message key. Registration and disposal replace the immutable subscription snapshot for that route. A publish looks up the snapshot and invokes its handlers sequentially in registration order. Disposing a handle removes it from future snapshots. A delivery in a snapshot already taken can still run. Cancellation during subscription applies to registration, and publish cancellation is forwarded to handlers and stops further dispatch. Unless the publish is canceled, a handler failure allows the remaining handlers to run before the publish reports the original exception or an aggregate. Concurrent publishes can invoke the same handler concurrently. The adapter delivers only to active subscriptions in the same instance and provides no persistence, retry, or acknowledgement guarantees.
