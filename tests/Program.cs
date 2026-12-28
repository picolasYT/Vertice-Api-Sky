using System.Net;
using System.Net.Http;
using System.Text;
using VerticeSky;
static void Assert(bool condition,string test){if(!condition)throw new Exception("FAIL: "+test);Console.WriteLine("PASS: "+test);}
static HttpResponseMessage Response(int code,string content,string type="application/json"){return new((HttpStatusCode)code){Content=new StringContent(content,Encoding.UTF8,type)};}
static VerticeClient Client(Func<HttpRequestMessage,CancellationToken,Task<HttpResponseMessage>> callback)=>new("https://test.invalid/v1","",new HttpClient(new FakeHandler(callback)));
static List<object> Messages()=>new(){new{role="user",content="Abrí la calculadora"}};
var raw="""{"answer":"Abriendo la calculadora","action":"open","label":"Calculadora","monitor":1,"x":null,"y":null,"x2":null,"y2":null,"target":"calculator","done":true}""";
var d=Decision.Parse(raw);Assert(d.Valid&&d.Action=="open"&&d.Target=="calculator"&&d.X==null&&d.Y==null,"Gemini: nullable coordinates and open");
Assert(Desktop.AllowedTarget(d.Target),"Action target is allowed");
var enclosed=Decision.Parse("Respuesta:\n```json\n"+raw+"\n```");Assert(enclosed.Action=="open"&&enclosed.Answer=="Abriendo la calculadora","Markdown wrapped JSON");
var nested=Decision.Parse("""{"response":"Aquí","action":{"type":"click","x":"0","y":"1000","monitor":"2","label":"botón"},"done":false}""");Assert(nested.Valid&&nested.X==0&&nested.Y==1000&&nested.Monitor==2&&!nested.Done,"Nested action and numeric strings");
var plain=Decision.Parse("""{"answer":"Hola","action":"none","x":null,"y":null,"target":""}""");Assert(plain.Answer=="Hola"&&plain.Action=="none","DeepSeek: text JSON with nulls");
Assert(Decision.Parse("Hola").Answer=="Hola","Normal text");
Assert(!Decision.Parse("""{"action":"open","target":"calculator" """).Valid,"Malformed control JSON is rejected");
Assert(!Decision.Parse("""{"action":"run_shell","target":"cmd"}""").Valid,"Unknown action is rejected");
Assert(LocalCommands.OpenTarget("Abrí la calculadora")=="calculator","Direct Spanish command routes locally");
Assert(LocalCommands.OpenTarget("Por favor, abre la calculadora")=="calculator","Direct polite command routes locally");
Assert(LocalCommands.OpenTarget("Abrí la calculadora y escribí algo")==null,"Compound commands are not swallowed");
Assert(LocalCommands.OpenTarget("¿Qué es la calculadora?")==null,"Questions do not launch applications");
var sse=string.Join("\n",new[]{"data: "+System.Text.Json.JsonSerializer.Serialize(new{choices=new[]{new{delta=new{content=raw[..60]}}}}),"data: "+System.Text.Json.JsonSerializer.Serialize(new{choices=new[]{new{delta=new{content=raw[60..]}}}}),"data: [DONE]",""});
var mock=Client((_,_)=>Task.FromResult(Response(200,sse,"text/event-stream")));
Assert(Decision.Parse(await mock.Complete("gemini-auto",Messages(),_=>{},CancellationToken.None)).Action=="open","Gemini SSE split JSON");
var normal=Client((_,_)=>Task.FromResult(Response(200,System.Text.Json.JsonSerializer.Serialize(new{choices=new[]{new{message=new{content=raw}}}}))));
Assert(Decision.Parse(await normal.Complete("deepseek",Messages(),_=>{},CancellationToken.None)).Action=="open","Non-stream JSON");
var rate=Client((_,_)=>{var r=Response(429,"""{"error":{"code":"provider_rate_limit","message":"Too many requests"}}""");r.Headers.RetryAfter=new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(60));return Task.FromResult(r);});
try{await rate.Complete("deepseek",Messages(),_=>{},CancellationToken.None);throw new Exception("FAIL: expected 429");}catch(ProviderException ex){Assert(ex.Status==429&&ex.Code=="provider_rate_limit"&&ex.RetryAfter==TimeSpan.FromSeconds(60),"DeepSeek 429 and Retry-After");}
var slow=Client(async(_,ct)=>{await Task.Delay(5000,ct);return Response(200,"{}");});
try{await slow.Complete("gpt-5.4-mini",Messages(),_=>{},CancellationToken.None,firstTimeout:TimeSpan.FromMilliseconds(80));throw new Exception("FAIL: expected timeout");}catch(ProviderException ex){Assert(ex.Status==408&&ex.Code=="first_token_timeout","GPT first-token timeout");}
using(var cancel=new CancellationTokenSource(60)){try{await slow.Complete("gpt",Messages(),_=>{},cancel.Token);throw new Exception("FAIL: expected cancellation");}catch(OperationCanceledException){Assert(true,"User stop cancels provider wait");}}
var tool=Decision.Parse(Decision.ToolJson("open_app","""{"app":"calculator"}"""));Assert(tool.Valid&&tool.Action=="open"&&tool.Target=="calculator","Native function-call arguments");
if(args.Contains("--launch-calculator")){Desktop.Open(d.Target);Console.WriteLine("PASS: Windows accepted the parsed calculator launch.");}
Console.WriteLine("All regressions passed.");
sealed class FakeHandler(Func<HttpRequestMessage,CancellationToken,Task<HttpResponseMessage>> callback):HttpMessageHandler {protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)=>callback(request,ct);}
