# Logging Standards

AGENTS please read this file and the `AGENT_LoggingMetricsTraces.md` file in the same directory. It contains best practices and other related information for this project.

## Goal

I would like to talk about how to read telemetry data as well as how to create it. Including some best practices. I would like to show a system that actually has telemetry configured so that people can see what it can be used for. In much of my thoughts I will use payroll systems as an example as it is something that I have done before.

- **Observable**: An observable system is one that enables you to understand its behavior from outside it.
- **Instrumented**: An instrumented system is one that emits all the data developers need to troubleshoot an issue.
- **OpenTelemetry**: is an observability framework and toolkit that you can use in your app to create, process, and emit telemetry data. It emits data in forms that common observability tools like Jaeger and Prometheus can use and analyze.

### Pillars of observability

The three pillars of observability are three different types of records that store the behavior of software components for later analysis:

- **Log**: a timestamped text record of what happened during the processing of a request.
- **Metric**: a measurement of a service captured at runtime. Metric values can be aggregated into statistics about a process, including:
    - Runtime statistics such as the memory used, or the number of garbage collections that occurred.
    - NPM package statistics such as the number of completed requests, request durations, or error counts.
    - Custom statistics that are specific to your app, such as the number of tasks created during a period of time.
- **Distributed Trace**: a record of all the units of work, often referred to as **Spans**, needed to handle an individual request. In a cloud-native app, many microservices and backing services may be involved in a single request and a distributed trace would show all of them as they collaborate to prepare the response.

> NOTE: In OpenTelemetry, any data that is not part of a distributed trace or a metric is considered to be a log, for example, events.

## Tracing

### How to make traces useful

- Descriptive Name
    - If you are in an endpoint don't just call the endpoint `POST` or `"token-get"`
    - lets say you have an endpint in a service called "public api" for creating an access token a name could be:
        - `public-api-access-token-get` or `GET /access-token` the first gives you a bit more to search in the name but doesn't tell you the specific path where the latter tell you the path but you would likely need to look at the meta data properties for the rest of the information.
            - Another way of naming would be `service-name/method-name`
        - In most situations most of endpoints are instrumented automatically by the open-telemetery auto instrumentation module in a manner similar to the the 2nd option
- a Low-Cardinality Name
    - This means that the name should *NOT* be unique every time it is called (don't use a GUID)
    - You want to be able to recognize the function that was called each time
- attached attributes (tags)
    - Make sure these are organized consistently and can be filtered
    - Tags should be used to help either group, filter, or analyze an event
        - grouping and filtering is more for narrowing down what events your work with
        - analyzing is a little more open ended, ideally these tags should be meaningful
        - tags should not be undefined, you can't search for is "property_x: undefined" that would give you back every log that was undefined which isn't helpful, as well as some systems don't even support it since most languages don't have "undefined" as a value the dev can actually work with
            - instead it is better to use null or some other placeholder value that can be searched for specifically (i'm sure there are reasons when this would be false too)

### Low-Cardinality

When you work with logs you should make sure that your logs are named the same when they do the same thing. For example, if you are logging that we retrieved data from a payroll provider you would want your connector to log the same way and same format as all other connectors for getting data from a payroll provider. See example:

do this:

```tsx
tracing.startActiveSpan("Retrieving {DataType} from {PayrollProviderSlug}", {
  DataType: "w2s",
  PayrollProviderSlug: ctx.payrollProvider.slug
})
tracing.startActiveSpan("Retrieving {DataType} from {PayrollProviderSlug}", {
  DataType: "hire-date",
  PayrollProviderSlug: ctx.payrollProvider.slug
})

```

instead of:

```tsx
tracing.startActiveSpan("Retrieving payroll data from PayrollProvider")
tracing.startActiveSpan("Retrieving hire-date from PayrollProvider")
```

<aside> 💡

NOTE: that `{PayrollProviderSlug}` template string syntax is supported specifically by structured log consumers. For example SEQ supports it DataDog also supports it as well as Grafana, and many others support this pattern either directly or using the parsed message which is usually sent with the data.

It is important to have this support primarily at the logger level, this means in .NET that would be the ILogger which natively supports this format. In the JavaScript world Winston is a common logger but at the time of this writing doesn't support Template string for logging other than via the `splat` method.

</aside>

This allows the use of templated or "structured" logs which can be filtered both on the value of the template variables as well as the content of the log itself. In addition, the logs in the first section are considered the same event and so can be grouped automatically together by most structured log processors like SEQ and DataDog. The bottom section both logs are considered separate events and so cannot be grouped automatically and you will need to write a query for, this also means dashboards cannot trigger off of the event and rather will need a custom query to be built.

### C# Configuration
By default in all modern versions of C# you can use the `Activity` and `ActivitySource` classes to setup telemetry for a project. These all use the IDisposable interface and are generally pretty easy to configure.

In C# for tracing it is preferred that you use a static class to setup the `ActivitySource`. There are several reasons for this, namely it allows you to instrument locations of your code where dependency injection (DI) is not readily available. Also currently the `ActivitySource` and related `Activity` classes are not currently testable (at least not easily) and can cause issues with Unit testing due to a lack of abstractions.
```cs 
public static class Observability
{
    private static Assembly _assembly = Assembly.GetExecutingAssembly();
    private static string _applicationName = _assembly.GetName().Name ?? "My.Custom.Library";
    private static string _applicationVersion = _assembly.GetName().Version?.ToString() ?? "unknown";
        
    public static ActivitySource Tracer = new ActivitySource(_applicationName, _applicationVersion);
}

public void DoTheThing() 
{
    using var span = Observability.Tracer.StartActivity();
    
    // do the stuff...
}
```


### Span Kinds

There are five span kinds that are used by open telemetry and those are `client`, `server`, `internal`, `producer`, and `consumer`. The `span.kind` tells a tracing backend how to assemble the trace.

The open telemetry specification states that, the parent of a `server` span often is a remote `client` span, which means that the child of a `client` span is usually a `server` span.

Similarly the parent of a `consumer` span is always a `producer` span and the child of a `producer` is always a `consumer`.

If a `span.kind` is not provided then the type is assumed to be `internal`. Obviously, this is also the case if it set to `internal` directly.

What do these actually mean?

- A `client` span represents a synchronous **outgoing** remote call such as an HTTP request or Database call.

- A `server` span represents a synchronous **incoming** remote call such as an HTTP request or remote procedure call (RPC).
    - An example of this would be every time public api is called from transact or any other service. The call of that endpoint should be a `server` span.
- An `internal` span represents operations which do not cross a server boundary. Things like instrumenting a function or method call or an koa.js middleware.
    - Examples of this are our

# Logging

## Efficient logging

Logging helps to make your microservice observable. When the app is tested, staged, and deployed to production, a thorough log code may enable rapid diagnosis of faults or bottlenecks. It's therefore tempting to log everything. However, although logging is rapid it doesn't have zero cost and you should be careful to log efficiently.

Vendors commonly bill Application Performance Management (APMs) systems based on the volume of data they ingest. Selecting the appropriate log level for your messages and the default collection levels can have a big effect on the monthly bill. Log collection levels can be set on per-provider basis, we could do this based on our `package: 'package-name-here'` tag that we use for our loggers.

While our system doesn't currently support it a great way of handling logs is to have logs out put based on a dynamic log level. Meaning for a given package (for example: `public-api.handlers`) we might only log anything of a level of `warn` or higher. However, if this log level filter is set based on a database or config that can be rapidly changed (like a feature flag) then you can have a lower volume of logs being exported until an error is detected then, automatically (or manually) increase the amount of logs that are output by changing the allowed log level to be more generic like `info` or `trace`.

### Template Strings

<aside> 💡

Some tools use these but don’t provide transports to use them in the console. They are pretty common in what are called `structured loggers` however, to know for sure if your logger support it you would just have to do some research. Like for example `winston` doesn’t natively support this but the observability frontends generally do.

You may find that while this might be a good idea in practice for your application it might be a little to difficult to switch to right of the bat.

</aside>

Generally tools like `seq` (i believe `pino` does this as well but I haven't tested it) use what are called `log template strings` rather than using string interpolation. While since the log is a string so it does support interpolation, that isn't why they recommend template strings instead.

What is a template string? A template string is a string that provides context to the logger as to where to insert values into the string. For example here is a logger call with a template string that could be used with `winston`.

```
logger.warn("The user {userId} exploded {explosionTimes} times", {
  userId: ctx.user._id.toString(), // the .toString() is needed because this is a mongo guid which for some reason doesn't convert to a string nicely by default *shrug*
  explosionTimes: 8,
  otherData: 'anything serializable here'
})

```

This log statement will out put something like the following (subject to the used logger): `WARN[10:08:2024T00:15:30Z]: The user 84184684846318 exploded 8 times` What is important to notice here is that `winston` replaced the template values with the named keys from the `metadata` object provided (note that some loggers do it based on parameter order rather than key name).

This is important because this is what it the "MESSAGE" looks like but not what the logger sees and not what tools like `datadog`, `seq`, or `grafana` see. They see a message closer to:

```json
{
  "level": "warn",
  "message": "The user {userId} exploded {explosionTimes} times",
  "data": {
	  "userId": "84184684846318",
	  "explosionTimes": 8,
	  "otherData": "anything serializable here"
  },
  "timestamp": "10:08:2024T00:15:30Z"
}

```

This allows tools like `datadog` to provide a clean message that is Low-Cardinality (assuming you provided one that way) while also still providing all of the data in a message format that is human readable. As the message above is still output to the `datadog` console as `WARN[10:08:2024T00:15:30Z]: The user 84184684846318 exploded 8 times` but you can search for a `{userId}` field which is embedded in the string and is called userId rather than searching for a userId value.

Now you might ask what is the difference between providing the template string and and interpolating. Good question, that comes down to the `Low-Cardinality` that I mentioned. The strings: `User bob is cool` and `User joe is cool` are not the same string and so you would have to create a custom query to find either of them or search off of a different term. Where as the string template `User {username} is cool` can be provided the values of `bob` and `joe` which will output to the message in a way that we still see the previous messages but allow us to find all messages that are this type of message. This is why it is important **NOT** to use string interpolation when using a structured logger.

Will you break a logger if you use interpolation? No, but you won't be able to use it effectively. So instead of doing:

```tsx
function foo(username: string) {
	logger.warn(`My username is ${username}`);
}

```

use template strings instead:

```tsx
function foo(username: string) {
	logger.warn(`My username is {username}`, {
		username,
	});
}

```

### Log Tracking

Sometimes it can be worth it to provided an `eventId` or `log identifier` to logs, so that you can identify particular logs. The need for this is mitigated when you use `string templates` as they should be Low-Cardinality already. This however can be used to create artificial low-cardinality.

Another place this can be used is when you think this log message might get updated over the course of time a bit more frequently than normal. This way you can always find any log that was used for this logs purpose.

I personally haven't had very many situations where I have really needed this but its helpful to know about.

### Observability Frontend

An observability frontend is a tool for visualizing telemetry data. Some examples of observability frontends are: `datadog`, `sentry`, `seq`, `aspire dashboard`, `jaeger`, `grafana`, `splunk`, `honeycomb`, and `dynatrace` . There are a million other ones so don’t feel like this a complete list by any means. Each of these tools generally has a specialization in what kind of telemetry data they process the best. For example, `datadog` is known for having some of the best log processing in the industry. Where `grafana` is really good all around and has tools to link all of your telemetry togeather, where you can view a trace/span and then click on it and be given all related traces and spans and any logs or metrics that have been produced in between those spans. My favorite tool to use is `grafana` but they all do a really good job.

# Metrics

A metric is a numeric measurement over time. Typically used to monitor the health of the application and generate alerts. They can be used for debugging but they are more commonly used for alerting and letting you know that something is wrong so that you can look into it. The more metrics you an alert on the faster you can identify that something went wrong.

### Naming Metrics

There are some general guidelines that OTEL provides for naming your metrics [**here**](https://github.com/open-telemetry/semantic-conventions/blob/main/docs/general/metrics.md#general-guidelines). Basically it boils down to, new metrics should not use an existing metric name, even if the old metric isn’t used anymore. Metrics should be namespaced, using [**attribute naming format**](https://github.com/open-telemetry/semantic-conventions/blob/main/docs/general/attribute-naming.md), should be lower case, namespaced, dot separated, don’t use namespaces as names.

What does it mean to not use a namespace as a name. If you have a metric named [`services.task.id`](http://services.task.id) then you would not be allowed to have `services.task` as another name as the `.task` portion of `services` is already a namespace and not a name.

Something you wouldn’t do is `services.task.clientName.completion` where `.clientName` is now a namespace of the metrics. The clientName is a client we might monitor for metrics but is not a metric in and of itself. As performance would be the metrics we are tracking not the specifics for clientName. Now that doesn’t mean we wouldn’t be able to narrow down the metrics to stuff related to ADP, just that the `"meter"` that is providing the metrics is not scoped to a particular connector. Instead that `meter` would be `services.task.completion` where this is the count of task completions over a given period of time. You would then create a query on the metrics for all `services.task.completion` events that occurred in a time frame that have the metadata of clientNames’s task id. This metadata is typically done by adding attributes to the meter via the otel library.

### What should you track with metrics

Think of metrics as tracking software KPIs (key performance indicators), if you know of a thing in the code that can be tracked over time with a number and if that number changes than something went or is going wrong then that should be a metric.

### Example Metrics to Track

- service metrics
    - active service requests - http requests to the server that have not yet resolved
    - request duration
    - database connections
    - error counts
    - cpu time - the cpu time used by the node process
    - request status codes `40x, 50x, 20x`
    - request methods `post, get, put`
- general metrics
    - task / task workflow creations
    - task status changed
    - currently queued tasks
    - how long does a task take to complete or fail
    - how often does a particular error occur
    - how many times do we run a query to our database
    - how often do we rate limit requests to our server
    - webhooks, how often and which ones, did we even send one
    - task completions
- verify
    - was a fields populated or not
    - was an api or browser method is used to get data
- deposit
    - html page load times

# Open Telemetry

Like stated earlier OpenTelemetry is an observability framework and toolkit that you can use in your app to create, process, and emit telemetry data.

Open Telemetry’s (OTEL) main job is to standardize how telemetry data is emitted from various services. This means that any service that implements telemetry using the OTEL format can communicate in the same way regardless of language or framework.

For example, if we had several tools, an api in .NET a small microservice in Node/Express and an ML tool in Python when we export telemetry data from these services we can import it into the `open telemetry collector` (I will talk about this as a tool in a minute). If each of these tools use OTEL as their telemetry protocol then they can all tall to the same tools using the same format. This also means that our terminology is the same (or similar) across every service which reduces cognitive complexity. On a more concrete note we can import otel data into the `OTEL Collector` I mentioned earlier (you can have more than one) where it will handle processing and batching of data and then route it to any or all of our telemetry frontends.

### Open Telemetry Collector

The OTEL Collector is a telemetry data aggregation and processing tool. You send any and all of your telemetry data to an otel collector and it will process it. What does it mean to process your telemetry data? Well that depends on what you want, there are a bunch of extensions that can be added to the otel collector and a handful of default ones. An example of some processing that could be done on incoming and outgoing telemetry data would be to batch all incoming telemetry data, sample 1 in every 10 events received, append an `x-api-key` header to any data going to honeycomb, and remove any data that matches the regex `\\kayden-is-weird\\` . The telemetry data after processing gets sent to the exporters, where it determines what kind of data it is and where it should go.

This is one of the coolest parts of the collector in my opinion. When you receive telemetry data you can mark that data to go to one or more other observability frontends. This means that all of your logs could be sent to datadog, seq, and grafana where your traces are sent to jaeger and grafana (tempo technically) and all metrics go only to grafana via prometheus. This means that the engineers can then use the observability tool that best represents the data, and that if you ever want to stop using a service or start using a new one all you do is change the collector config file and you're done (not counting anything you need to do in the observability frontends own configuration). You don’t need to reconfigure your services as they are all already pointing to the otel collector that is closest to them.

In addition, you don’t need to use only one otel collector, if you have a system that warrants the collectors being closer to the service itself you can have the collector be a sidecar to each pod in k8s and then still talk to the services you need. This approach requires a bit more configuration but allows more flexibility and scaling per service that is being instrumented.

Another important note is that the `open telemetry collector` has two versions the contributor and standard versions. They are very similar but the contrib version has 3rd party extensions and tools in it depending on the image you use. This allows you to setup receivers that are in non-otel protocol format as well as some custom processors and exporters. An example of this would be lets say you don’t use otel for your metrics you instead use prometheus’s format then you could use the contrib version to allow your collector to read the prometheus protocol for any metric data that comes in on a specific port.

### Open Telemetry on the Frontend

This is sort of an experimental field, and you can read more about it here ([https://opentelemetry.io/docs/languages/js/getting-started/browser/](https://opentelemetry.io/docs/languages/js/getting-started/browser/)). Basically the intent of this is to allow you to instrument your frontend with the same tools that you do your backend and to have a standard protocol for tracking user sessions and events. This is very similar to what tools like `mixpanel` and `Heap` however, because this is still experimental most companies don’t support it fully or at all just yet. I think this will likely be the way the industry eventually moves as far as frontend user event tracking but right now it is not there and probably won't be for some time yet. But it's good to know it exists so that one day if you need it maybe it will be ready by then.