\# RouteWatch – Verification Record



\*\*Date:\*\* November 30, 2026  

\*\*Application:\*\* RouteWatch  

\*\*Target platform:\*\* Windows x64  

\*\*Framework:\*\* .NET 10



\## 1. Automated Test Results



\*\*Command executed:\*\*



```powershell

dotnet test RouteWatch.sln

```



\*\*Result:\*\* PASSED



| Result | Count |

|---|---:|

| Total tests | 9 |

| Passed | 9 |

| Failed | 0 |

| Skipped | 0 |



The test suite includes the implemented shipment test cases TC-01 through TC-08.



\## 2. Manual Acceptance Tests



\### MA-01 – Delayed Server Response



\*\*Procedure:\*\*

1\. Start the HubLink service.

2\. Enable the MA-01 delay test option.

3\. Refresh shipment data.

4\. Observe the desktop application's responsiveness while the request is delayed.



\*\*Expected result:\*\* The application remains responsive while waiting for the server response.



\*\*Actual result:\*\* The application remained responsive during the delayed request.



\*\*Status:\*\* PASS



\### MA-01 – Server Unavailable



\*\*Procedure:\*\*

1\. Stop the HubLink service.

2\. Return to RouteWatch.

3\. Attempt to refresh shipment data.



\*\*Expected result:\*\* The application reports the connection failure and preserves previously saved shipment records.



\*\*Actual result:\*\* The application displayed a connection error. The five previously saved shipment records remained visible.



\*\*Status:\*\* PASS



\### MA-02 – Published Application



\*\*Procedure:\*\*

1\. Publish the application using the self-contained Windows x64 configuration.

2\. Navigate to the publish output folder.

3\. Launch `RouteWatch.Desktop.exe` directly, without running it through Visual Studio.



\*\*Expected result:\*\* The published application launches and runs independently of Visual Studio.



\*\*Actual result:\*\* The published executable launched successfully outside Visual Studio.



\*\*Status:\*\* PASS



\## 3. Build and Publish Verification



\*\*Build and test command:\*\*



```powershell

dotnet test RouteWatch.sln

```



\*\*Publish command:\*\*



```powershell

dotnet publish RouteWatch.Desktop/RouteWatch.Desktop.csproj -c Release -r win-x64 --self-contained true

```



\*\*Publish output:\*\*



`RouteWatch.Desktop/bin/Release/net10.0/win-x64/publish/`



\*\*Result:\*\* Build and publish completed successfully.



\## 4. Overall Verification



| Verification | Result |

|---|---|

| Automated tests | PASS |

| MA-01 – Delayed response | PASS |

| MA-01 – Server unavailable | PASS |

| MA-02 – Published application | PASS |

| Release publish | PASS |



\*\*Overall Status: PASSED\*\*



All recorded automated and manual verification checks completed successfully.

