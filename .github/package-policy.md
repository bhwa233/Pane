The public CI build checks for Windows user-profile paths in the release payload.
The build runner's own profile and the shared Public profile are allowed.

```forbidden
[A-Z]:[\\/]+Users[\\/]+(?!(?:runneradmin|Public)[\\/])[^\\/\x00\s"'<>]+[\\/]
```
