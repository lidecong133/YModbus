# Third-Party Notices

This file records the current dependency inventory for the YModbus open-source core repository.

Review this file before each public release and update it when package versions or distribution scope changes.

## Runtime Packages

| Package | Version | Scope | License |
| --- | --- | --- | --- |
| System.IO.Ports | 9.0.2 | Serial-port adapter support in `YModbus.Serial` | MIT |
| Microsoft.Bcl.AsyncInterfaces | 8.0.0 | `netstandard2.0` compatibility for `YModbus` | MIT |
| System.Memory | 4.5.5 | `netstandard2.0` compatibility for `YModbus` | MIT |
| System.Threading.Tasks.Extensions | 4.5.4 | `netstandard2.0` compatibility for `YModbus` | MIT |

## Test-Only Packages

| Package | Version | Scope | License |
| --- | --- | --- | --- |
| coverlet.collector | 10.0.1 | Test coverage collection | MIT |
| Microsoft.NET.Test.Sdk | 18.6.0 | Test SDK | MIT |
| xunit | 2.9.3 | Test framework | Apache-2.0 |
| xunit.runner.visualstudio | 3.1.5 | Test runner | Apache-2.0 |

Transitive packages should be reviewed from restored package metadata before each release.
