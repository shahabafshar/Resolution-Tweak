# Contributing to Resolution Tweak

Thank you for your interest in contributing to Resolution Tweak! This document provides guidelines and information for contributors.

## 🚀 Getting Started

### Prerequisites
- Visual Studio 2022 or .NET 6.0 SDK
- Windows 10/11 development environment
- Git

### Setup
1. Fork the repository
2. Clone your fork locally
3. Create a feature branch: `git checkout -b feature/your-feature-name`
4. Make your changes
5. Test thoroughly
6. Commit your changes: `git commit -m "Add feature: description"`
7. Push to your fork: `git push origin feature/your-feature-name`
8. Create a Pull Request

## 🛠️ Development Guidelines

### Code Style
- Follow existing C# coding conventions
- Use meaningful variable and method names
- Add XML documentation for public methods
- Keep methods focused and concise

### Error Handling
- Always wrap Windows API calls in try-catch blocks
- Provide meaningful error messages
- Log errors appropriately (use `#if DEBUG` for console output)

### Testing
- Test on multiple monitor configurations
- Test with different Windows versions (10/11)
- Test edge cases (unsupported resolutions, monitor disconnection)
- Verify safety features work correctly

### UI Guidelines
- Maintain the responsive 3-column layout
- Ensure accessibility (proper tab order, screen reader support)
- Keep the interface clean and intuitive
- Test on different screen sizes

## 🔧 Building and Testing

### Build Commands
```bash
# Debug build
dotnet build ResolutionTweak/ResolutionTweak.csproj --configuration Debug

# Release build
dotnet build ResolutionTweak/ResolutionTweak.csproj --configuration Release

# Clean build
dotnet clean ResolutionTweak/ResolutionTweak.csproj
dotnet build ResolutionTweak/ResolutionTweak.csproj
```

### Testing
- Run the application as administrator
- Test resolution changes on a secondary monitor if possible
- Verify the 15-second test mode works correctly
- Test error handling with invalid inputs

## 📋 Pull Request Guidelines

### Before Submitting
- [ ] Code compiles without errors or warnings
- [ ] All tests pass
- [ ] Code follows project style guidelines
- [ ] Documentation is updated
- [ ] Changes are tested on multiple configurations

### Pull Request Template
```markdown
## Description
Brief description of the changes

## Type of Change
- [ ] Bug fix
- [ ] New feature
- [ ] Documentation update
- [ ] Performance improvement
- [ ] Code refactoring

## Testing
Describe how you tested the changes

## Screenshots (if applicable)
Add screenshots for UI changes

## Checklist
- [ ] My code follows the style guidelines
- [ ] I have tested my changes
- [ ] I have updated the documentation
- [ ] My changes generate no new warnings
```

## 🐛 Bug Reports

### Bug Report Template
```markdown
## Bug Description
Clear description of the bug

## Steps to Reproduce
1. Step 1
2. Step 2
3. Step 3

## Expected Behavior
What should happen

## Actual Behavior
What actually happens

## Environment
- Windows Version: [e.g., Windows 11 22H2]
- .NET Runtime: [e.g., .NET 6.0.25]
- Monitor Configuration: [e.g., Dual monitors, different resolutions]
- Graphics Card: [e.g., NVIDIA RTX 3080]

## Additional Information
Any other relevant information
```

## 💡 Feature Requests

### Feature Request Template
```markdown
## Feature Description
Clear description of the requested feature

## Use Case
Why this feature would be useful

## Proposed Implementation
How you think it could be implemented

## Alternatives Considered
Other approaches you've considered

## Additional Information
Any other relevant information
```

## 📚 Documentation

### Code Documentation
- Add XML comments for public methods
- Update README.md for new features
- Update build scripts if needed
- Document any new dependencies

### User Documentation
- Update usage instructions
- Add screenshots for new features
- Update troubleshooting guides

## 🔒 Security

### Guidelines
- Never log sensitive information
- Validate all user inputs
- Use appropriate Windows API calls
- Require administrative privileges for system changes

### Reporting Security Issues
If you discover a security vulnerability, please report it privately to the maintainers rather than creating a public issue.

## 🤝 Community

### Communication
- Be respectful and constructive
- Help other contributors
- Ask questions if you're unsure
- Share your knowledge and experience

### Recognition
Contributors will be recognized in:
- README.md contributors section
- Release notes
- Project documentation

## 📞 Getting Help

If you need help or have questions:
1. Check existing issues and discussions
2. Create a new issue with the appropriate template
3. Ask in discussions
4. Contact maintainers directly

## 🎯 Areas for Contribution

### High Priority
- Bug fixes
- Performance improvements
- Better error handling
- Additional monitor support

### Medium Priority
- New resolution presets
- UI improvements
- Documentation updates
- Testing and validation

### Low Priority
- Code refactoring
- Style improvements
- Additional features
- Platform support

---

Thank you for contributing to Resolution Tweak! Your contributions help make this tool better for everyone.
