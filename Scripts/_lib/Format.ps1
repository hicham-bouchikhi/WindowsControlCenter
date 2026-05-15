function Format-Bytes($b) {
    if ($null -eq $b -or $b -le 0) { return '0 B' }
    if ($b -ge 1TB) { return '{0:N1} TB' -f ($b / 1TB) }
    if ($b -ge 1GB) { return '{0:N1} GB' -f ($b / 1GB) }
    if ($b -ge 1MB) { return '{0:N1} MB' -f ($b / 1MB) }
    if ($b -ge 1KB) { return '{0:N1} KB' -f ($b / 1KB) }
    "$b B"
}
