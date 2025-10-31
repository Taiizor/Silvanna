# Security Policy

## Supported Versions

We release patches for security vulnerabilities. Which versions are eligible for receiving such patches depends on the CVSS v3.0 Rating:

| Version | Supported          | End of Support |
| ------- | ------------------ | -------------- |
| 1.0.x   | ✅ Fully supported | Active         |
| 0.x.x   | ❌ Not supported   | 2024-10-31     |

## Reporting a Vulnerability

We take the security of Silvanna seriously. If you have discovered a security vulnerability in Silvanna, we appreciate your help in disclosing it to us in a responsible manner.

### Reporting Process

**⚠️ Please do not report security vulnerabilities through public GitHub issues.**

Instead, please report them via one of the following methods:

1. **GitHub Security Advisories** (Preferred)
   - Go to https://github.com/Taiizor/Silvanna/security/advisories
   - Click "New draft security advisory"
   - Fill in the details of the vulnerability

2. **Email**
   - Send an email to security@silvanna.dev
   - Encrypt your findings using our PGP key (if available)

### What to Include

Please include the following information:

- Type of issue (e.g., buffer overflow, SQL injection, cross-site scripting, etc.)
- Full paths of source file(s) related to the manifestation of the issue
- The location of the affected source code (tag/branch/commit or direct URL)
- Any special configuration required to reproduce the issue
- Step-by-step instructions to reproduce the issue
- Proof-of-concept or exploit code (if possible)
- Impact of the issue, including how an attacker might exploit it

### Response Timeline

- **Initial Response**: Within 48 hours
- **Status Update**: Within 5 business days
- **Resolution Timeline**: Depends on severity
  - Critical: 7 days
  - High: 14 days
  - Medium: 30 days
  - Low: 90 days

## Security Vulnerability Classification

We use the Common Vulnerability Scoring System (CVSS) v3.0 to assess and prioritize vulnerability reports:

| Severity | CVSS Score | Response Time | Example                                    |
| -------- | ---------- | ------------- | ------------------------------------------ |
| Critical | 9.0 - 10.0 | 7 days        | Remote code execution                     |
| High     | 7.0 - 8.9  | 14 days       | Privilege escalation                      |
| Medium   | 4.0 - 6.9  | 30 days       | Cross-site scripting                      |
| Low      | 0.1 - 3.9  | 90 days       | Denial of service with high complexity    |

## Security Best Practices for Users

When using Silvanna in production:

1. **Keep Dependencies Updated**
   - Regularly update Silvanna to the latest version
   - Monitor security advisories

2. **Secure Configuration**
   - Don't expose benchmark results publicly without authentication
   - Sanitize any user input used in benchmarks
   - Use secure communication channels for cloud integration

3. **Access Control**
   - Limit access to benchmark configuration
   - Review custom diagnosers and reporters for security issues

4. **Monitoring**
   - Monitor for unexpected behavior
   - Log security-relevant events

## Security Features

Silvanna includes several security features:

- **Process Isolation**: Benchmarks run in isolated processes
- **Resource Limits**: Configurable resource constraints
- **Input Validation**: All inputs are validated
- **Secure Defaults**: Security-first default configurations

## Disclosure Policy

When we receive a security report, we will:

1. Confirm the receipt of your vulnerability report
2. Validate the vulnerability
3. Work on a fix and release plan
4. Keep you informed about the progress
5. Credit you for the discovery (unless you prefer to remain anonymous)

## Security Updates

Security updates will be released as:

- **Patches**: For current major version
- **Advisory**: Published on GitHub Security Advisories
- **Announcement**: In release notes and changelog

## Contact

For any security-related questions, contact:
- Security Team: security@silvanna.dev
- GitHub Security Advisories: https://github.com/Taiizor/Silvanna/security

## Attribution

We would like to thank the following individuals for responsibly disclosing security issues:

- (Your name could be here!)

---

*This security policy is adapted from [GitHub's Security Policy template](https://github.com/github/security-policy) and follows industry best practices.*
