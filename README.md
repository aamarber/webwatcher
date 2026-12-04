# webwatcher
A command line application to watch periodically a website to check if it has changed. If changed, it will beep for a while and show through console the differences in the HTML.

Requires the .NET 11 runtime.

Requests time out after 30 seconds. Connection failures, timeouts, and unsuccessful HTTP responses are logged to standard error and retried after the configured polling interval. Failed requests do not replace the last successful page used for comparison.

## Launch instrutions
To launch it, run:
dotnet webwatcher.dll.

### Arguments
They can be passed on order or they will be asked after the launch through console.

{0} : the url to check periodically

{1} : a css selector to specify only a subsection of the document to compare periodically (empty to compare the whole page)

{2} : the polling interval in seconds (defaults to 60)

Example:

dotnet webwatcher.dll https://www.github.com .pagehead
