[CmdletBinding()]
param(
    [string]$ApiBaseUrl = "http://localhost:5203",
    [string]$FrontendBaseUrl = "http://localhost:52356"
)

$ErrorActionPreference = "Stop"

function To-JsonBody {
    param([object]$Value)

    return $Value | ConvertTo-Json -Depth 10
}

function New-TestUser {
    param(
        [string]$BaseUrl,
        [Microsoft.PowerShell.Commands.WebRequestSession]$Session,
        [string]$Username,
        [string]$Nickname,
        [string]$Password
    )

    $response = Invoke-RestMethod `
        -Method Post `
        -Uri "$BaseUrl/api/auth/register" `
        -WebSession $Session `
        -ContentType "application/json" `
        -Body (To-JsonBody @{
            username = $Username
            nickname = $Nickname
            email = "$Username@example.com"
            password = $Password
        })

    if (-not $response.user.id) {
        throw "User registration failed for $Username."
    }

    return $response
}

function Assert-True {
    param(
        [bool]$Condition,
        [string]$Message
    )

    if (-not $Condition) {
        throw $Message
    }
}

function Wait-HttpReady {
    param(
        [string]$Url,
        [int]$Attempts = 30,
        [int]$DelaySeconds = 2
    )

    for ($attempt = 1; $attempt -le $Attempts; $attempt++) {
        try {
            Invoke-WebRequest -UseBasicParsing -Uri $Url | Out-Null
            return
        }
        catch {
            if ($attempt -eq $Attempts) {
                throw "Service is not ready: $Url"
            }

            Start-Sleep -Seconds $DelaySeconds
        }
    }
}

$stamp = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
$password = "Pass123!"

$user1Name = "smoke_u1_$stamp"
$user2Name = "smoke_u2_$stamp"
$proxyName = "smoke_proxy_$stamp"

$session1 = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$session2 = New-Object Microsoft.PowerShell.Commands.WebRequestSession
$proxySession = New-Object Microsoft.PowerShell.Commands.WebRequestSession

Wait-HttpReady -Url "$ApiBaseUrl/health"
Wait-HttpReady -Url "$FrontendBaseUrl/"

$user1 = New-TestUser -BaseUrl $ApiBaseUrl -Session $session1 -Username $user1Name -Nickname "Smoke One" -Password $password
$user2 = New-TestUser -BaseUrl $ApiBaseUrl -Session $session2 -Username $user2Name -Nickname "Smoke Two" -Password $password

$me1 = Invoke-RestMethod -Method Get -Uri "$ApiBaseUrl/api/auth/me" -WebSession $session1
Assert-True ($me1.id -eq $user1.user.id) "GET /api/auth/me returned the wrong user."

$usersSearch = @(Invoke-RestMethod -Method Get -Uri "$ApiBaseUrl/api/users?query=$user2Name" -WebSession $session1)
Assert-True (@($usersSearch | Where-Object { $_.id -eq $user2.user.id }).Count -gt 0) "GET /api/users did not find the second user."

$directChat = Invoke-RestMethod -Method Post -Uri "$ApiBaseUrl/api/chats/direct/$($user2.user.id)" -WebSession $session1
Assert-True (-not [string]::IsNullOrWhiteSpace($directChat.id)) "Direct chat was not created."

$message = Invoke-RestMethod `
    -Method Post `
    -Uri "$ApiBaseUrl/api/chats/$($directChat.id)/messages" `
    -WebSession $session1 `
    -ContentType "application/json" `
    -Body (To-JsonBody @{
        text = "hello smoke"
        attachments = @()
    })
Assert-True ($message.text -eq "hello smoke") "Direct message was not sent."

$edited = Invoke-RestMethod `
    -Method Patch `
    -Uri "$ApiBaseUrl/api/messages/$($message.id)" `
    -WebSession $session1 `
    -ContentType "application/json" `
    -Body (To-JsonBody @{ text = "hello smoke edited" })
Assert-True ($edited.text -eq "hello smoke edited") "Message edit failed."

$deleted = Invoke-RestMethod -Method Delete -Uri "$ApiBaseUrl/api/messages/$($message.id)?forAll=true" -WebSession $session1
Assert-True ($deleted.isDeleted -eq $true) "Message delete-for-all failed."

$chatMessages = @(Invoke-RestMethod -Method Get -Uri "$ApiBaseUrl/api/chats/$($directChat.id)/messages" -WebSession $session2)
Assert-True (@($chatMessages | Where-Object { $_.id -eq $message.id -and $_.isDeleted }).Count -gt 0) "Deleted chat message is not visible to the recipient."

$channel = Invoke-RestMethod `
    -Method Post `
    -Uri "$ApiBaseUrl/api/channels" `
    -WebSession $session1 `
    -ContentType "application/json" `
    -Body (To-JsonBody @{
        name = "Smoke Channel $stamp"
        description = "docker smoke channel"
        avatar = ""
        isPrivate = $false
        username = "smokechan$stamp"
    })
Assert-True (-not [string]::IsNullOrWhiteSpace($channel.id)) "Channel was not created."

$globalSearch = Invoke-RestMethod -Method Get -Uri "$ApiBaseUrl/api/search?query=Smoke" -WebSession $session1
Assert-True (@($globalSearch.channels | Where-Object { $_.id -eq $channel.id }).Count -gt 0) "GET /api/search did not find the created channel."

$joinResult = Invoke-RestMethod `
    -Method Post `
    -Uri "$ApiBaseUrl/api/channels/$($channel.id)/join" `
    -WebSession $session2 `
    -ContentType "application/json" `
    -Body (To-JsonBody @{ inviteCode = "" })
Assert-True ($joinResult.id -eq $channel.id) "Second user could not join the public channel."

$channelMessage = Invoke-RestMethod `
    -Method Post `
    -Uri "$ApiBaseUrl/api/channels/$($channel.id)/messages" `
    -WebSession $session1 `
    -ContentType "application/json" `
    -Body (To-JsonBody @{
        text = "channel smoke"
        attachments = @()
    })
Assert-True ($channelMessage.text -eq "channel smoke") "Channel message was not sent."

$channelMessages = @(Invoke-RestMethod -Method Get -Uri "$ApiBaseUrl/api/channels/$($channel.id)/messages" -WebSession $session2)
Assert-True (@($channelMessages | Where-Object { $_.id -eq $channelMessage.id }).Count -gt 0) "Second user cannot read channel messages."

$profile = Invoke-RestMethod `
    -Method Patch `
    -Uri "$ApiBaseUrl/api/users/me/profile" `
    -WebSession $session1 `
    -ContentType "application/json" `
    -Body (To-JsonBody @{
        username = $user1Name
        nickname = "Smoke One Updated"
        email = "$user1Name@example.com"
        bio = "backend smoke test"
        avatar = ""
    })
Assert-True ($profile.nickname -eq "Smoke One Updated") "Profile update failed."

$appearance = Invoke-RestMethod `
    -Method Patch `
    -Uri "$ApiBaseUrl/api/users/me/appearance" `
    -WebSession $session1 `
    -ContentType "application/json" `
    -Body (To-JsonBody @{
        theme = "custom"
        appearance = @{
            mode = "custom"
            primaryColor = "#2AABEE"
            accentColor = "#FF8800"
            backgroundColor = "#F4F6F8"
            sidebarColor = "#FFFFFF"
            chatBackground = "#E9EEF2"
            outgoingBubbleColor = "#D1F4CC"
            incomingBubbleColor = "#FFFFFF"
            textColor = "#1F2933"
            mutedTextColor = "#52606D"
            fontScale = 1.0
            radius = 16
        }
    })
Assert-True ($appearance.theme -eq "custom") "Appearance update failed."

$logout = Invoke-RestMethod -Method Post -Uri "$ApiBaseUrl/api/auth/logout" -WebSession $session1
Assert-True ($logout.success -eq $true) "Logout failed."

$proxyUser = New-TestUser -BaseUrl $FrontendBaseUrl -Session $proxySession -Username $proxyName -Nickname "Proxy Smoke" -Password $password
$proxyMe = Invoke-RestMethod -Method Get -Uri "$FrontendBaseUrl/api/auth/me" -WebSession $proxySession
Assert-True ($proxyMe.id -eq $proxyUser.user.id) "Frontend nginx proxy auth flow failed."

[pscustomobject]@{
    status = "ok"
    apiBaseUrl = $ApiBaseUrl
    frontendBaseUrl = $FrontendBaseUrl
    user1Id = $user1.user.id
    user2Id = $user2.user.id
    directChatId = $directChat.id
    channelId = $channel.id
    proxyUserId = $proxyUser.user.id
} | ConvertTo-Json -Compress
