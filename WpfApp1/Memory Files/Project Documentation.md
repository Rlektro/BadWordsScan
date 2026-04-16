# Project Documentation

## Overview
This project is a WPF (Windows Presentation Foundation) application designed to search for prohibited words in files across all available drives. The application follows the MVVM (Model-View-ViewModel) pattern to ensure a clean separation of concerns and maintainable code.

## Functionality
The application provides the following key functionalities:
- **Search for prohibited words**: Users can input or load a list of prohibited words from a file.
- **Scan drives**: The application scans all available drives (hard drives, USB drives) for files containing these prohibited words.
- **Generate report**: Creates a report file containing information about found files, their paths, sizes, and the number of prohibited words found.
- **Top prohibited words**: Displays the top 10 most frequently found prohibited words.
- **Progress tracking**: Shows the progress of the scanning process using progress bars.
- **Control options**: Allows users to pause, resume, and stop the scanning process.
- **Single instance**: Ensures the application can only be run in one instance.
- **Command line support**: Can be run from the command line without a visual interface.

## Architecture
The application is structured using the MVVM pattern:
- **Model**: Represents the data and business logic of the application.
- **View**: Defines the user interface using XAML.
- **ViewModel**: Acts as an intermediary between the View and the Model, providing data and commands for the View.

## Main Components

### App.config
**Purpose**: Configuration file for the application.
**Content**: Contains application settings and configuration details.
**Functionality**: Used to store configuration information that can be read by the application at runtime.

### App.xaml
**Purpose**: Main application file for WPF (Windows Presentation Foundation) applications.
**Content**: Contains the application definition and resources.
**Functionality**: Defines the entry point for the application and global resources.

### App.xaml.cs
**Purpose**: Code-behind file for App.xaml.
**Content**: Contains the application logic and event handlers.
**Functionality**: Provides the code logic for the application startup and shutdown events.

### ApplicationViewModel.cs
**Purpose**: ViewModel class for the application.
**Content**: Contains properties and commands for data binding.
**Functionality**: Provides data and logic for the user interface.

### MainWindow.xaml
**Purpose**: Main window of the application.
**Content**: Contains the XAML markup for the main window.
**Functionality**: Defines the layout and appearance of the main window.

### MainWindow.xaml.cs
**Purpose**: Code-behind file for MainWindow.xaml.
**Content**: Contains the logic for the main window.
**Functionality**: Provides the code logic for the main window events and interactions.

### RelayCommand.cs
**Purpose**: Implementation of the RelayCommand pattern.
**Content**: Contains the RelayCommand class.
**Functionality**: Provides a way to bind commands to UI elements in MVVM (Model-View-ViewModel) pattern.

### WordsScanner.cs
**Purpose**: Class for scanning words.
**Content**: Contains the WordsScanner class.
**Functionality**: Provides functionality for scanning and processing words.

### WpfApp1.csproj
**Purpose**: Project file for the WPF application.
**Content**: Contains project settings and references.
**Functionality**: Defines the project structure and dependencies.

### WpfApp1.csproj.user
**Purpose**: User-specific project file.
**Content**: Contains user-specific project settings.
**Functionality**: Stores user-specific settings for the project.

## Requirements
The application must meet the following requirements:
- Allow users to input or load a list of prohibited words.
- Scan all available drives for files containing these words.
- Generate a report with details of found files and statistics.
- Display progress using progress bars.
- Allow users to pause, resume, and stop the scanning process.
- Ensure only one instance of the application can run at a time.
- Support command line execution without a visual interface.

## Usage
1. **Input Prohibited Words**: Enter prohibited words manually or load from a file.
2. **Start Scanning**: Click the "Start" button to begin scanning all available drives.
3. **View Progress**: Monitor the progress using the progress bars.
4. **Control Scanning**: Use the interface to pause, resume, or stop the scanning process.
5. **View Report**: After scanning, view the generated report for details on found files and statistics.

## Implementation Details
- **Multithreading**: The application uses multithreading to efficiently scan files across multiple drives.
- **File Handling**: Implements file handling to read and process files.
- **Report Generation**: Generates a detailed report with statistics and top prohibited words.
- **User Interface**: Provides a user-friendly interface with progress tracking and control options.

## Command Line Support
The application can be run from the command line without displaying the visual interface. This is useful for automated scanning and reporting.

## Future Enhancements
- **Customizable Scan Locations**: Allow users to specify specific drives or directories to scan.
- **Advanced Reporting**: Enhance the report with more detailed statistics and visualizations.
- **Performance Optimization**: Improve scanning performance for large drives and files.