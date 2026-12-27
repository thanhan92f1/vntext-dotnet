# Security policy

## Supported versions

Only the latest released version receives fixes.

## Reporting a vulnerability

Please use GitHub's private vulnerability reporting
(**Security → Report a vulnerability** on the repository page) instead of opening a public issue.
Include the affected version, a minimal reproduction and the impact you observed. You should get
a first answer within a week.

## Scope notes

VnText is a pure string-processing library with no I/O. The validators check structure only and
must not be used as proof of identity; see the Limitations section of the README. Inputs are
processed in linear time, but callers handling untrusted data should still cap input length.
