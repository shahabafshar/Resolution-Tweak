# Changelog

All notable changes to Resolution Tweak will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- GitHub repository setup with comprehensive documentation
- Issue and pull request templates
- GitHub Actions CI/CD workflow
- Contributing guidelines

## [1.0.0] - 2024-12-19

### Added
- Initial release of Resolution Tweak
- WPF-based user interface with 3-column responsive layout
- Multi-monitor detection and management
- Custom resolution input with validation
- Supported resolution enumeration with smart deduplication
- Screen fill detection indicators (✓, ⚠, ★)
- 15-second test mode with automatic rollback
- Progressive resolution compatibility testing
- Quick preset buttons (HD, Full HD, 2K, 4K)
- Current resolution detection and display
- Single-click to populate custom fields
- Double-click to set and apply resolutions
- Administrative privilege requirements
- Comprehensive error handling and user feedback
- Debug mode with console output (`--debug-resolution` flag)
- Dynamic window sizing and positioning
- Monitor change detection and window repositioning
- Aspect ratio calculation and display
- Status updates and progress feedback

### Technical Features
- Windows Display API integration via P/Invoke
- DEVMODE structure handling for display modes
- Monitor enumeration and selection
- Resolution testing and application
- Color depth and refresh rate support
- Input validation and sanitization
- Global exception handling
- Thread-safe UI updates

### Safety Features
- Test mode with countdown timer
- Automatic rollback on test expiration
- User confirmation for permanent changes
- Input validation and error checking
- Administrative privilege enforcement
- Graceful error handling

### UI/UX Features
- Responsive 3-column layout
- Monitor information panel
- Custom resolution settings panel
- Actions and quick settings panel
- Visual indicators for screen fill compatibility
- Tooltips and helpful hints
- Status summary display
- Grid splitters for column resizing

## [0.9.0] - Development Phase

### Development History
- Initial project setup and WPF application structure
- Windows Display API integration
- Basic resolution management functionality
- Safety features implementation
- UI development and testing
- Bug fixes and improvements
- Performance optimizations
- User experience enhancements

---

## Version History Notes

- **1.0.0**: First stable release with all core features
- **0.9.0**: Development and testing phase
- **Unreleased**: Future development and improvements

## Contributing to Changelog

When adding new features or fixing bugs, please update this changelog following the established format. Include:
- Clear description of changes
- Categorization (Added, Changed, Deprecated, Removed, Fixed, Security)
- Version number and date
- Any breaking changes or migration notes
