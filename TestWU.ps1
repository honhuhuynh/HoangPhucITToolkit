$Session = New-Object -ComObject "Microsoft.Update.Session"
$Searcher = $Session.CreateUpdateSearcher()
$Searcher.Online = $true
$Result = $Searcher.Search("IsInstalled=0 and Type='Driver'")
$Result.Updates | Select-Object Title
